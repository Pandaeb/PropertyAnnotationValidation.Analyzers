using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Immutable;
using System.Linq;

namespace PropertyAnnotationValidation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class RequiredPropertyAssignmentAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "PAV001";
    private const string Category = "Validation";

    private static readonly LocalizableString Title = 
        new LocalizableResourceString(nameof(Resources.AnalyzerTitle), Resources.ResourceManager, typeof(Resources));
    
    private static readonly LocalizableString MessageFormat = 
        new LocalizableResourceString(nameof(Resources.AnalyzerMessageFormat), Resources.ResourceManager, typeof(Resources));
    
    private static readonly LocalizableString Description = 
        new LocalizableResourceString(nameof(Resources.AnalyzerDescription), Resources.ResourceManager, typeof(Resources));

    public static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
        DiagnosticId,
        Title,
        MessageFormat,
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        description: Description);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => 
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        
        context.RegisterSyntaxNodeAction(AnalyzeObjectCreationExpression, SyntaxKind.ObjectCreationExpression);
        context.RegisterSyntaxNodeAction(AnalyzeObjectInitializerExpression, SyntaxKind.ObjectInitializerExpression);
    }

    private void AnalyzeObjectCreationExpression(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not ObjectCreationExpressionSyntax objectCreation)
        {
            return;
        }

        SemanticModel semanticModel = context.SemanticModel;
        if (semanticModel.GetSymbolInfo(objectCreation.Type).Symbol is not INamedTypeSymbol typeSymbol)
        {
            return;
        }
        
        if (!HasRequiredProperties(typeSymbol))
        {
            return;
        }

        // Get required properties
        System.Collections.Generic.List<string> requiredProperties = GetRequiredProperties(typeSymbol);
        var assignedProperties = new System.Collections.Generic.HashSet<string>();

        // Check object initializer assignments first
        if (objectCreation.Initializer != null)
        {
            System.Collections.Generic.List<string> initializerAssignments = GetAssignedProperties(objectCreation.Initializer);
            foreach (string assignment in initializerAssignments)
            {
                assignedProperties.Add(assignment);
            }
        }

        // Check if constructor initializes required properties
        if (semanticModel.GetSymbolInfo(objectCreation).Symbol is IMethodSymbol constructorSymbol)
        {
            // Get constructor parameters
            ImmutableArray<IParameterSymbol> constructorParameters = constructorSymbol.Parameters;
            
            // For each required property, check if there's a constructor parameter that could initialize it
            foreach (string requiredProperty in requiredProperties)
            {
                if (assignedProperties.Contains(requiredProperty))
                {
                    continue; // Already assigned in object initializer
                }

                // Look for constructor parameter that matches the property name
                IParameterSymbol? matchingParameter = constructorParameters.FirstOrDefault(p => 
                    string.Equals(p.Name, requiredProperty, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Name, requiredProperty.Replace("Id", ""), StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Name, $"set{requiredProperty}", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(p.Name, $"with{requiredProperty}", StringComparison.OrdinalIgnoreCase));
                
                if (matchingParameter != null)
                {
                    assignedProperties.Add(requiredProperty);
                }
            }
        }

        // Report missing properties
        var missingProperties = requiredProperties.Except(assignedProperties).ToList();
        if (missingProperties.Any())
        {
            Location location = objectCreation.Initializer?.OpenBraceToken.GetLocation() ?? objectCreation.GetLocation();
            ReportMissingProperties(context, typeSymbol, location, missingProperties);
        }
    }

    private void AnalyzeObjectInitializerExpression(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not InitializerExpressionSyntax initializer || 
            initializer.Kind() != SyntaxKind.ObjectInitializerExpression)
        {
            return;
        }

        SemanticModel semanticModel = context.SemanticModel;

        // Find the parent object creation or assignment
        SyntaxNode? parent = initializer.Parent;
        INamedTypeSymbol? typeSymbol = null;
        Location? location = null;

        if (parent is ObjectCreationExpressionSyntax objectCreation)
        {
            typeSymbol = semanticModel.GetSymbolInfo(objectCreation.Type).Symbol as INamedTypeSymbol;
            location = initializer.OpenBraceToken.GetLocation();
        }
        else if (parent is AssignmentExpressionSyntax assignment && assignment.Left is IdentifierNameSyntax identifierName)
        {
            typeSymbol = semanticModel.GetTypeInfo(identifierName).Type as INamedTypeSymbol;
            location = initializer.OpenBraceToken.GetLocation();
        }
        else if (parent is EqualsValueClauseSyntax equalsValueClause && equalsValueClause.Parent is VariableDeclaratorSyntax variableDeclarator)
        {
            typeSymbol = semanticModel.GetTypeInfo(variableDeclarator).Type as INamedTypeSymbol;
            location = initializer.OpenBraceToken.GetLocation();
        }

        if (typeSymbol == null || !HasRequiredProperties(typeSymbol))
        {
            return;
        }

        System.Collections.Generic.List<string> assignedProperties = GetAssignedProperties(initializer);
        System.Collections.Generic.List<string> requiredProperties = GetRequiredProperties(typeSymbol);
        var missingProperties = requiredProperties.Except(assignedProperties).ToList();

        if (missingProperties.Any())
        {
            ReportMissingProperties(context, typeSymbol, location ?? initializer.GetLocation(), missingProperties);
        }
    }

    private void ReportMissingProperties(SyntaxNodeAnalysisContext context, 
        INamedTypeSymbol typeSymbol, 
        Location location, 
        System.Collections.Generic.List<string>? missingProperties = null)
    {
        System.Collections.Generic.List<string> requiredProperties = GetRequiredProperties(typeSymbol);
        System.Collections.Generic.List<string> propertiesToReport = missingProperties ?? requiredProperties;

        var diagnostic = Diagnostic.Create(
            Rule,
            location,
            typeSymbol.Name,
            string.Join(", ", propertiesToReport));

        context.ReportDiagnostic(diagnostic);
    }

    private bool HasRequiredProperties(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.GetMembers()
            .OfType<IPropertySymbol>()
            .Any(prop => IsRequiredProperty(prop));
    }

    private System.Collections.Generic.List<string> GetRequiredProperties(INamedTypeSymbol typeSymbol)
    {
        return typeSymbol.GetMembers()
            .OfType<IPropertySymbol>()
            .Where(IsRequiredProperty)
            .Select(prop => prop.Name)
            .ToList();
    }

    private bool IsRequiredProperty(IPropertySymbol propertySymbol)
    {
        return propertySymbol.GetAttributes()
            .Any(attr => attr.AttributeClass?.ToDisplayString() == "System.ComponentModel.DataAnnotations.RequiredAttribute");
    }

    private System.Collections.Generic.List<string> GetAssignedProperties(InitializerExpressionSyntax initializer)
    {
        return initializer.Expressions
            .OfType<AssignmentExpressionSyntax>()
            .Where(assignment => assignment.Left is IdentifierNameSyntax)
            .Select(assignment => ((IdentifierNameSyntax)assignment.Left).Identifier.ValueText)
            .ToList();
    }
}
