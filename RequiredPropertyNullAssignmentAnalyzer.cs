using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System.Collections.Immutable;
using System.Linq;

namespace PropertyAnnotationValidation.Analyzers;

[DiagnosticAnalyzer(LanguageNames.CSharp)]
public class RequiredPropertyNullAssignmentAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "PAV002";
    private const string Category = "Validation";

    private static readonly LocalizableString Title = 
        new LocalizableResourceString(nameof(Resources.NullAssignmentTitle), Resources.ResourceManager, typeof(Resources));
    
    private static readonly LocalizableString MessageFormat = 
        new LocalizableResourceString(nameof(Resources.NullAssignmentMessageFormat), Resources.ResourceManager, typeof(Resources));
    
    private static readonly LocalizableString Description = 
        new LocalizableResourceString(nameof(Resources.NullAssignmentDescription), Resources.ResourceManager, typeof(Resources));

    public static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
        DiagnosticId,
        Title,
        MessageFormat,
        Category,
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: Description);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => 
        ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        
        context.RegisterSyntaxNodeAction(AnalyzeAssignmentExpression, SyntaxKind.SimpleAssignmentExpression);
        context.RegisterSyntaxNodeAction(AnalyzeObjectInitializerExpression, SyntaxKind.ObjectInitializerExpression);
    }

    private void AnalyzeAssignmentExpression(SyntaxNodeAnalysisContext context)
    {
        if (context.Node is not AssignmentExpressionSyntax assignment)
        {
            return;
        }

        if (assignment.Left is not MemberAccessExpressionSyntax memberAccess)
        {
            return;
        }

        SemanticModel semanticModel = context.SemanticModel;
        if (semanticModel.GetSymbolInfo(memberAccess).Symbol is not IPropertySymbol propertySymbol)
        {
            return;
        }
        
        if (!IsRequiredProperty(propertySymbol))
        {
            return;
        }

        // Check if the right side is null
        if (IsNullExpression(assignment.Right))
        {
            var diagnostic = Diagnostic.Create(
                Rule,
                assignment.GetLocation(),
                propertySymbol.Name);

            context.ReportDiagnostic(diagnostic);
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

        if (parent is ObjectCreationExpressionSyntax objectCreation)
        {
            typeSymbol = semanticModel.GetSymbolInfo(objectCreation.Type).Symbol as INamedTypeSymbol;
        }
        else if (parent is AssignmentExpressionSyntax assignment && assignment.Left is IdentifierNameSyntax identifierName)
        {
            typeSymbol = semanticModel.GetTypeInfo(identifierName).Type as INamedTypeSymbol;
        }
        else if (parent is EqualsValueClauseSyntax equalsValueClause && equalsValueClause.Parent is VariableDeclaratorSyntax variableDeclarator)
        {
            typeSymbol = semanticModel.GetTypeInfo(variableDeclarator).Type as INamedTypeSymbol;
        }

        if (typeSymbol == null)
        {
            return;
        }

        // Check each assignment in the object initializer
        foreach (ExpressionSyntax expression in initializer.Expressions)
        {
            if (expression is AssignmentExpressionSyntax assignment && 
                assignment.Left is IdentifierNameSyntax identifierName)
            {
                IPropertySymbol? propertySymbol = typeSymbol.GetMembers()
                    .OfType<IPropertySymbol>()
                    .FirstOrDefault(prop => prop.Name == identifierName.Identifier.ValueText);

                if (propertySymbol != null && IsRequiredProperty(propertySymbol) && IsNullExpression(assignment.Right))
                {
                    var diagnostic = Diagnostic.Create(
                        Rule,
                        assignment.GetLocation(),
                        propertySymbol.Name);

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }

    private bool IsRequiredProperty(IPropertySymbol property)
    {
        return property.GetAttributes()
            .Any(attr => attr.AttributeClass?.Name == "RequiredAttribute" ||
                         attr.AttributeClass?.Name == "Required" ||
                         attr.AttributeClass?.ToDisplayString() == "System.ComponentModel.DataAnnotations.RequiredAttribute");
    }

    private bool IsNullExpression(ExpressionSyntax expression)
    {
        return expression switch
        {
            // Literal null (e.g., null)
            LiteralExpressionSyntax literal when literal.Token.IsKind(SyntaxKind.NullKeyword) => true,
            
            // default expressions (e.g., default)
            DefaultExpressionSyntax => true,
            
            // default(T) expressions (e.g., default(string))
            InvocationExpressionSyntax invocation 
                when invocation.Expression is IdentifierNameSyntax identifier 
                && identifier.Identifier.ValueText == "default" => true,
            
            // Conditional null coalescing that results in null (e.g., someVariable ?? null)
            BinaryExpressionSyntax binary when binary.Kind() == SyntaxKind.CoalesceExpression &&
                IsNullExpression(binary.Right) => true,
            
            _ => false
        };
    }
}
