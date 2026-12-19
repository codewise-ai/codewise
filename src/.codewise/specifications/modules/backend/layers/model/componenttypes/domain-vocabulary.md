<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/domain-vocabulary -->
# Domain vocabulary

## Purpose

Enumerations that name a domain concept and are stored under each model boundary's `Enums` folder.

## Path template

Codewise.Model/{{ cw.pascal_case boundaryId }}/Enums/{{ cw.pascal_case componentId }}.cs

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Enum documentation. |
| `values` | `record`, many | Vocabulary values: `name`, `wire`, `aliases`, `is_default`, `description`. |
