---
name: dotnet11-ddd-webapi
description: Generate and refactor Domain-Driven Design (DDD) code for .NET 11 Web APIs using classic MVC Controllers, optional Result or C# union types, and MediatR or custom command/query handlers. Use when creating or refactoring entities, value objects, aggregates, domain events, handlers, or controllers in a .NET 11 DDD project.
---

# dotnet11-ddd-webapi

## Summary

Generate and refactor Domain-Driven Design (DDD) building blocks and classic Web API controllers for .NET 11 projects. Focus exclusively on code generation and refactoring across Domain, Application, and Api layers while keeping business invariants and HTTP concerns cleanly separated.

## When to Use

* Creating new DDD Domain elements such as Aggregate Roots, Entities, Value Objects, Domain Events, or domain specifications.
* Generating or refactoring Application layer commands, queries, MediatR handlers, or custom handler pipelines.
* Implementing or refactoring classic ASP.NET Core MVC Controllers and request/response DTOs using Result or C# union types.
* Refactoring anemic models or fat controllers into rich domain models and thin handlers.

## Steps

1. **Inspect or Establish Layer Boundaries**

   Keep the Domain project free of ASP.NET Core, EF Core, and messaging references. Place use cases and handler contracts in Application, and place thin `ControllerBase` endpoints and DTO mappings in the Web API layer.

2. **Model Rich Domain Building Blocks**

   Encapsulate state mutations behind expressive domain methods and factory methods that enforce invariants before mutating state or raising Domain Events. Use immutable Value Objects for concepts defined by their attributes rather than identity, and avoid anemic public setters on Aggregate Roots and Entities.

3. **Implement Commands, Queries, and Handlers**

   Model state-changing operations as Commands and read operations as Queries. Support both MediatR (`IRequest<T>`, `IRequestHandler<TRequest, TResponse>`) and lightweight custom handler interfaces (`ICommandHandler<TCommand, TResult>`, `IQueryHandler<TQuery, TResult>`), matching the existing project style or user choice.

4. **Return Explicit Outcome Types**

   When using a Result pattern or C# union types, represent expected domain outcomes (such as validation errors, not-found cases, conflict states, and success values) explicitly in the return type instead of throwing exceptions for normal business rule failures.

5. **Keep Controllers Thin**

   In classic Controllers (`[ApiController]`, `[Route("api/[controller]")]`), map incoming request DTOs to commands or queries, delegate execution to the dispatcher or handler, translate Result or union outcomes into `ActionResult<T>` and `ProblemDetails` responses, and map domain results to response DTOs.

6. **Refactor Safely**

   When refactoring existing code, move business rules and state guards out of controllers and services into Aggregates or Value Objects first, preserve public API contracts unless a change is requested, and highlight any remaining cross-layer dependencies.

## Gotchas

* Do not leak domain entities or domain events directly out of Controller action responses; map to dedicated API DTOs.
* Do not put HTTP status codes, route attributes, or request DTOs inside the Domain or Application layers.
* Do not mix MediatR and custom handler abstractions inconsistently within the same feature unless requested during migration.
* Keep scope focused on code generation and refactoring rather than test suites or database migration setup unless explicitly asked.