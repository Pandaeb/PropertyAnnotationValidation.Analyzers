# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2025-12-19

### Added
- Initial release of Property Annotation Validation Analyzers
- **PAV001**: Analyzer that detects when properties marked with `[Required]` attribute are not assigned in object initializers or constructor calls
- **PAV002**: Analyzer that warns when properties marked with `[Required]` attribute are explicitly assigned `null`
- Support for object initializers, constructor calls, and mixed patterns
- Support for nested objects with required properties
- Comprehensive error messages with exact line locations
- Integration with Visual Studio Error List and IntelliSense
- Support for .NET Standard 2.0 and higher
- Support for C# 8.0 and higher

### Features
- Automatic detection of missing required property assignments
- Pattern matching for constructor parameter detection
- Case-insensitive property name matching
- Support for common naming conventions (Id, set, with prefixes)
- Real-time analysis during development
- Clear, actionable error messages

### Created by
- **Paweł Szulc** - Original creator and developer

### Technical Details
- Built with Microsoft.CodeAnalysis.CSharp 4.5.0
- Targets .NET Standard 2.0 for maximum compatibility
- Follows Roslyn analyzer best practices
- Includes proper release tracking and documentation
