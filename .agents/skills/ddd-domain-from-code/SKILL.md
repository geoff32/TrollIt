---
name: ddd-domain-from-code
description: Model a DDD domain from existing legacy or procedural code by extracting domain concepts, invariants, entities, value objects, aggregates, domain events, and bounded context boundaries. Use when reverse-engineering a domain model from existing codebases, controllers, services, database models, or legacy classes.
---

# ddd-domain-from-code

## Summary

Extract a clean Domain-Driven Design (DDD) domain model from existing code. Identify business rules buried in controllers, services, or data models, and organize them into explicit entities, value objects, aggregates, and domain events.

## When to Use

* Reverse-engineering a domain model from existing legacy code, controllers, or service classes.
* Identifying implicit business rules, state transitions, and invariants hidden in procedural logic or CRUD models.
* Separating domain concepts from persistence, transport DTOs, and infrastructure concerns in an existing codebase.
* Defining candidate aggregates, value objects, and domain events before refactoring code.

## Steps

1. **Map Observed Behaviors and Data**

   Inspect the provided code to list nouns (candidate entities, value objects, or external concepts), verbs (commands, state transitions, or domain actions), and conditions (invariants, guards, or business rules).

2. **Separate Domain Concepts from Technical Noise**

   Distinguish true business concepts from HTTP requests, DTOs, database tables, ORM attributes, logging, and framework plumbing. Flag ambiguous terms for ubiquitous language clarification.

3. **Distinguish Entities and Value Objects**

   Group attributes that have an independent lifecycle and identity into Entities. Group attributes that describe a concept by value, require validation, or have no standalone identity into immutable Value Objects.

4. **Define Aggregate Boundaries and Invariants**

   Cluster closely coupled entities around a single Aggregate Root that enforces consistency invariants during state changes. Keep references across aggregates by identifier rather than direct object graphs unless strong coupling requires otherwise.

5. **Identify Domain Events and Ambiguities**

   Surface notable business occurrences triggered after state changes as Domain Events. List any unclear rules, hidden assumptions, or missing constraints found in the existing code instead of inventing unverified business rules.

## Gotchas

* Do not treat every database table or DTO as a domain entity or aggregate root.
* Do not invent business rules that are absent from the code; mark unclear behavior as an open question or assumption.
* Do not jump straight to infrastructure or framework code before the domain concepts, boundaries, and invariants are clear.
* Keep the output focused on domain modeling from existing code rather than writing full production infrastructure or test suites unless requested.