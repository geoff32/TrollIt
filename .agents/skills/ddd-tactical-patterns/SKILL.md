---
name: ddd-tactical-patterns
description: Design and model Domain-Driven Design (DDD) tactical patterns including Entities, Value Objects, Aggregates, Aggregate Roots, Domain Events, Domain Services, Repositories, Factories, and Specifications. Use when designing rich domain models, enforcing business invariants, defining aggregate boundaries, or structuring tactical building blocks inside a Bounded Context.
---

# ddd-tactical-patterns

## Summary

Design and model Domain-Driven Design (DDD) tactical building blocks inside a Bounded Context. Structure business behavior, state transitions, and consistency boundaries using rich domain objects while isolating infrastructure and persistence concerns.

## When to Use

* Designing internal domain models within a Bounded Context using Entities, Value Objects, and Aggregates.
* Defining Aggregate Roots and transactional consistency boundaries to protect business invariants.
* Modeling Domain Events, Domain Services, Factories, Specifications, and Repository contracts.
* Refactoring anemic domain models where business logic lives outside domain objects.

## Steps

1. **Identify Entities and Value Objects**

   Model concepts that require continuity and a distinct lifecycle as **Entities** with explicit identity equality. Model descriptive concepts defined purely by their attributes (such as money, dates, addresses, or identifiers) as immutable **Value Objects** with structural equality and self-validation.

2. **Define Aggregates and Aggregate Roots**

   Group entities and value objects that must remain transactionally consistent into an **Aggregate**. Designate a single **Aggregate Root** as the sole entry point for external modifications so all state transitions enforce aggregate invariants.

3. **Encapsulate Behavior and Invariants**

   Replace public property setters with intention-revealing domain methods on Entities and Aggregate Roots. Validate preconditions before mutating state and keep cross-aggregate references by identifier rather than direct object graphs.

4. **Model Domain Events and Domain Services**

   Capture significant business occurrences that happen during state changes as immutable **Domain Events** named in the past tense. Use stateless **Domain Services** only when a business operation spans multiple aggregates or does not naturally belong to a single Entity or Value Object.

5. **Define Factories and Repository Contracts**

   Use **Factories** (or static factory methods) when constructing complex aggregates requires multi-step invariant checks. Define **Repository** interfaces in the domain layer strictly for Aggregate Roots, keeping persistence details in infrastructure.

## Gotchas

* Do not expose mutable collections or public setters on Aggregate Roots that allow callers to bypass invariant checks.
* Do not create a Repository per database table or child entity; repositories belong only to Aggregate Roots.
* Do not bloat Domain Services with orchestration or application workflow logic that belongs in the Application layer.
* Keep tactical modeling language-agnostic unless a specific target stack is requested.