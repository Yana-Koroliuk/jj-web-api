# JAM Web API

[![CI with .NET](https://github.com/Yana-Koroliuk/jj-web-api/actions/workflows/ci.yml/badge.svg)](https://github.com/Yana-Koroliuk/jj-web-api/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](https://opensource.org/licenses/MIT)

## Relevance
Today, journaling is widely recognized as an effective practice for self-reflection and personal growth. However, standard digital journals only provide space for writing entries without structured external feedback, while regular mentorship or professional guidance remains costly and difficult to access consistently. Combining daily journaling with AI-driven analysis and context retrieval makes structured reflection, pattern recognition, and actionable recommendations accessible to everyone.

## About Program
JAM Web API (Journaling Amplified Mentorship) is a REST API for keeping structured journals and receiving personalized AI feedback on each entry from a chosen AI mentor. Users can organize entries into journals, assign tags and mood ratings, choose or create AI mentors with distinct communication styles, turn AI recommendations into trackable action items, detect long-term behavioral patterns, and monitor activity on an analytics overview dashboard. Convenient and secure access to the API is provided via Keycloak using OpenID Connect and JWT bearer tokens, along with role-based access control and strict per-user resource ownership checks. Free-tier daily AI quotas and unlimited Pro subscriptions are handled through Stripe checkout and idempotent webhooks.

To ground mentor feedback in the user's history, the API implements Retrieval-Augmented Generation (RAG) with incremental SHA-256 indexing, OpenAI embeddings, hybrid search (BM25 + vector) in Azure AI Search isolated by `userId`, and graceful fallback to recent SQL entries. Every LLM response is validated against a strict structural contract with an automatic repair attempt and safe fallback. Learn more about the API endpoints from the Swagger UI.

The project was developed on the .NET 8 ecosystem using ASP.NET Core, Entity Framework Core, a custom CQRS pipeline with FluentValidation and Scrutor decorators, Microsoft.Extensions.AI, Azure SQL Server, Azure AI Search, Azure Blob Storage, and Stripe SDK. Verification and automated integration testing were performed against real SQL Server containers.

## Built with
#### Back-end
* C# / .NET 8 (LTS)
* ASP.NET Core - REST API, Middleware & Dependency Injection
* Entity Framework Core - ORM & Code-First Migrations
* Azure SQL Server - Relational Database System
* Keycloak - Identity Provider (OpenID Connect & JWT)
* OpenAI & Microsoft.Extensions.AI - LLM Integration & Embeddings
* Azure AI Search - Hybrid Search (BM25 + Vector) for RAG
* Azure Blob Storage - Object Storage for Mentor Avatars
* Stripe SDK - Subscriptions & Webhooks
* FluentValidation & Scrutor - Validation & Custom CQRS Pipeline
* OpenTelemetry & .NET Aspire - Observability & Local Orchestration
#### Dev dependencies
* xUnit - Testing Framework
* Testcontainers.MsSql - SQL Server Containers for Integration Tests
* Respawn - Database Reset Between Tests
* Bogus - Test Data Generation
* Microsoft.AspNetCore.Mvc.Testing - End-to-End HTTP API Testing

## Help

If you have any questions, create an issue and start a discussion on
[GitHub](https://github.com/Yana-Koroliuk/jj-web-api/issues).

## License
This project is [MIT](https://opensource.org/licenses/MIT) licensed.
