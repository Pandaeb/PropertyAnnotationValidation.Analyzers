# Property Annotation Validation Analyzers

A collection of Roslyn analyzers that help ensure required properties are properly initialized in C# DTOs and models.

**Created by Paweł Szulc**

## Features

- **PAV001**: Detects when properties marked with `[Required]` attribute are not assigned in object initializers or constructor calls
- **PAV002**: Warns when properties marked with `[Required]` attribute are explicitly assigned `null`

## Installation

Add the package to your project:

```xml
<PackageReference Include="PropertyAnnotationValidation.Analyzers" Version="1.0.0" PrivateAssets="all" />
```

## Usage

The analyzers automatically detect issues in your code. No additional configuration is required.

### Example 1: Missing Required Properties (WCA001)

```csharp
public class UserDto
{
    [Required] public Guid Id { get; init; }
    [Required] public string Email { get; init; } = string.Empty;
    public string? FirstName { get; init; }
}

// ❌ This will trigger PAV001 error
var user = new UserDto
{
    // Id and Email are required but missing - analyzer will catch this
    FirstName = "John"
};

// ✅ This will not trigger any errors
var user = new UserDto
{
    Id = Guid.NewGuid(),
    Email = "john@example.com",
    FirstName = "John"
};
```

### Example 2: Null Assignment to Required Property (WCA002)

```csharp
public class ProductDto
{
    [Required] public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
}

// ❌ This will trigger PAV002 warning
var product = new ProductDto
{
    Name = null, // Required property assigned null - analyzer will warn
    Price = 99.99m
};

// ✅ This will not trigger any warnings
var product = new ProductDto
{
    Name = "Test Product",
    Price = 99.99m
};
```

### Example 3: Constructor Initialization (No Errors)

```csharp
public class OrderDto
{
    [Required] public Guid OrderId { get; init; }
    [Required] public string Status { get; init; } = string.Empty;
    
    public OrderDto(Guid orderId, string status)
    {
        OrderId = orderId;
        Status = status;
    }
}

// ✅ This will not trigger any errors - constructor properly initializes required properties
var order = new OrderDto(Guid.NewGuid(), "Pending");
```

## Configuration

The analyzers respect your project's `.editorconfig` settings and work with:
- Object initializers
- Constructor calls
- Mixed constructor + object initializer patterns
- Nested objects with required properties

## Requirements

- .NET Standard 2.0 or higher
- C# 8.0 or higher
- Visual Studio 2019 or higher / Visual Studio Code with C# extension

## Contributing

This analyzer is part of the WiseCommerce project. For issues and contributions, please contact the development team.

## License

MIT License - see LICENSE file for details.
