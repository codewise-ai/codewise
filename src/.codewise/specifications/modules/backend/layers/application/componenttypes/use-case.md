<!-- model-item-uri: modules/backend/@LAYERS/application/@COMPONENTTYPES/use-case -->
# Use cases

## Purpose

Flat application use cases that own their request and response contracts and expose a single `Execute` method.

## Path template

Codewise.Application/{{ cw.pascal_case boundaryId }}/Usecases/{{ cw.pascal_case componentId }}.cs

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Optional doc comment. |
| `imports` | `text`, many | Using directives. |
| `className` | `text` | Use-case class name. |
| `request` | `record` | Inline request: `name`, `fields` (`type`, `name`, `default`). |
| `responses` | `record`, many | Inline response records: `name`, `fields` (`type`, `name`, `default`). |
| `ports` | `record`, many | Constructor ports: `type`, `name`. |
| `returns` | `text` | `Execute` return type. |
| `body` | `text` | Statements after the null check. |
