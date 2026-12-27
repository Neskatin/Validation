# Changelog - SecureHive.Validation

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/)
and this project adheres to [Semantic Versioning](http://semver.org/).

## [Unreleased]

### Added

- Added the separate `SecureHive.Validation.AspNetCore` package for automatic Minimal API endpoint validation.
- Added synchronous and asynchronous endpoint validation with request services, request cancellation, collection traversal, standard validation problem responses, and `DisableValidation()` support.

### Changed

- Moved the repository to GitHub; packages are published to GitHub Packages.
- Packages now target `net11.0` and use the `net11.0` version of `SecureHive.ErrorOr`.
- Custom validation errors now retain their property name in error metadata even when the property has no validation attributes.

## [1.0.0] - 2026-07-11

### Added

- Initial release of `SecureHive.Validation`.
- Added source-generated validation for `[ValidatableObject]` types.
- Added synchronous, asynchronous, custom, and nested validation support.
- Added built-in validation attributes for required values, ranges, comparisons, regex, enums, allowed/denied values, length, and Base64 strings.
- Added `SecureHive.ErrorOr` result integration.
