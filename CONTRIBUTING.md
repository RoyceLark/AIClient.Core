# Contributing to CoreAIClient

Thank you for your interest in contributing to CoreAIClient! We welcome contributions from the community.

## Getting Started

1. Fork the repository
2. Clone your fork: `git clone https://github.com/yourusername/CoreAIClient.git`
3. Create a feature branch: `git checkout -b feature/my-feature`
4. Make your changes
5. Run tests: `dotnet test`
6. Commit your changes: `git commit -m "Add my feature"`
7. Push to your fork: `git push origin feature/my-feature`
8. Create a Pull Request

## Development Setup

### Prerequisites

- .NET 8.0 SDK or later
- Your favorite IDE (Visual Studio, Rider, or VS Code)

### Building the Project

```bash
dotnet restore
dotnet build
```

### Running Tests

```bash
dotnet test
```

## Code Guidelines

- Follow C# coding conventions
- Write XML documentation for public APIs
- Add unit tests for new features
- Ensure all tests pass before submitting PR
- Keep code changes focused and atomic

## Adding a New Provider

To add support for a new AI provider:

1. Create a new project: `CoreAIClient.Providers.YourProvider`
2. Implement `BaseAIProvider` abstract class
3. Add DTOs for provider's API format
4. Implement streaming if supported
5. Add provider registration extension in `ServiceCollectionExtensions`
6. Add tests
7. Update README with supported models

## Pull Request Process

1. Update the README.md with details of changes if applicable
2. Update the CHANGELOG.md following the existing format
3. The PR will be merged once you have the sign-off of at least one maintainer

## Code of Conduct

Be respectful and constructive in all interactions. We're all here to build something great together.

## Questions?

Feel free to open an issue or start a discussion if you have questions!
