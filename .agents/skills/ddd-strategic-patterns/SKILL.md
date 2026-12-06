---
name: ddd-strategic-patterns
description: Model Domain-Driven Design (DDD) strategic patterns including Bounded Contexts, Ubiquitous Language, Context Mapping (Shared Kernel, Customer-Supplier, Conformist, Anticorruption Layer, Open Host Service, Published Language), Partnership, and Separate Ways. Use when designing system boundaries, mapping relationships between domains or teams, resolving integration coupling, or decomposing a system into bounded contexts.
---

# ddd-strategic-patterns

## Summary

Design and analyze Domain-Driven Design (DDD) strategic patterns for software systems. Identify Bounded Context boundaries, establish Ubiquitous Language, and define explicit Context Mapping relationships to manage coupling and integration between models.

## When to Use

* Defining or refining Bounded Context boundaries across a new or existing system.
* Aligning Ubiquitous Language and spotting term drift or semantic collisions across teams or modules.
* Mapping relationships between contexts using Context Mapping patterns (Shared Kernel, Customer-Supplier, Conformist, Anticorruption Layer, Open Host Service, Published Language, Partnership, Separate Ways).
* Deciding how to integrate with legacy systems, third-party APIs, or neighboring teams without leaking external models into the core domain.

## Steps

1. **Identify Candidate Bounded Contexts**

   Group domain concepts around cohesive business capabilities, clear linguistic boundaries, and distinct consistency or ownership scopes. Avoid forcing a single unified model across areas where the same term carries different meanings or rules.

2. **Establish the Ubiquitous Language**

   Capture core domain terms, definitions, and state transitions within each Bounded Context. Flag overloaded terms across contexts so translations are explicit rather than implicit.

3. **Determine Context Relationships and Direction**

   For each pair of interacting contexts, identify upstream (supplier) and downstream (consumer) roles, team autonomy, and dependency direction. Choose the Context Mapping pattern that best fits the power dynamic and translation needs:

   * **Shared Kernel**: A small, tightly coordinated model shared by two closely aligned contexts.
   * **Customer-Supplier**: Downstream needs shape upstream priorities through explicit agreements.
   * **Conformist**: Downstream adopts the upstream model directly to avoid translation cost.
   * **Anticorruption Layer (ACL)**: Downstream translates external or legacy models into its own domain model to protect invariants.
   * **Open Host Service (OHS) & Published Language**: Upstream exposes a standardized protocol and documented exchange format for multiple consumers.
   * **Partnership**: Two contexts evolve together with coordinated releases and shared goals.
   * **Separate Ways**: Contexts have no integration need and evolve independently.

4. **Document Boundaries, Contracts, and Open Questions**

   Summarize each context's responsibilities, key concepts, integration patterns, and translation points. Record ambiguities or organizational constraints that require stakeholder confirmation before implementation.

## Gotchas

* Do not equate a Bounded Context automatically with a single microservice, database, or repository without checking domain and team boundaries.
* Do not apply a Shared Kernel or Conformist relationship casually when doing so distorts core domain language or creates tight release coupling.
* Do not hide translation logic inside core domain entities; isolate model translation at context boundaries such as an Anticorruption Layer or integration adapter.
* Do not invent organizational dynamics or integration contracts not supported by the provided context; mark unverified assumptions explicitly.