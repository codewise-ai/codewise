<!-- model-item-uri: modules/backend/@LAYERS/application/@COMPONENTTYPES/contract -->
# Contracts

## Purpose

Shared application contracts, one per file, with an optional domain mapper.

## Path template

Codewise.Application/{{ cw.pascal_case boundaryId }}/Contracts/{{ cw.pascal_case componentId }}.cs

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Optional doc comment. |
| `imports` | `text`, many | Using directives. |
| `name` | `text` | Contract name. |
| `fields` | `record`, many | A contract field: `name`, `type`, `many`, `meaning`. |
| `mapper` | `record` | Optional mapper: `name`, `source`, `result`, `fields` (`target`, `source`, `convert`). |
