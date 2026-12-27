# Changelog - SecureHive.Validation

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/)
and this project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.1.0] - 2026-12-27

### Added

- Native AOT and trimming compatibility for `SecureHive.Validation` and `SecureHive.Validation.AspNetCore`.
- Native AOT sample, run by `make aot`.

### Fixed

- `[IsInEnum]` no longer throws `NotSupportedException` for `[Flags]` enums in Native AOT apps.

## [1.0.1] - 2026-12-27

### Changed

- Rewrote and condensed `README.md`.

### Fixed

- Fixed the GitHub Actions deployment environment name.

## [1.0.0] - 2026-12-27

### Added

- Initial release of `SecureHive.Validation` and `SecureHive.Validation.AspNetCore` targeting `net11.0`.
- Source-generated validation for `[ValidatableObject]` types with synchronous, asynchronous, custom, and nested validation support.
- Built-in validation attributes for required values, lengths, ranges, comparisons, regular expressions, enums, allowed/denied values, and Base64 strings, plus custom `ValidationAttribute` extensibility.
- Display name, data classification masking, and structured `SecureHive.ErrorOr` error integration with property metadata.
- Automatic ASP.NET Core Minimal API endpoint validation in `SecureHive.Validation.AspNetCore` with request services, cancellation, collection traversal, `.resx` message localization, standard validation problem responses, and `DisableValidation()` support.
