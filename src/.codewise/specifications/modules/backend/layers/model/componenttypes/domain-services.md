<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/domain-services -->
# Domain services

## Purpose

Pure domain services that enforce architecture invariants without depending on storage, file formats, or delivery concerns.

## Path template

Codewise.Model/{{ cw.pascal_case boundaryId }}/Services/{{ cw.pascal_case componentId }}.cs

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Service documentation. |
| `operations` | `record`, many | Named domain operations: `name`, `description`, `input`, `result`, `text`. |
| `rules` | `record`, many | Named domain rules: `name`, `description`, `input`, `text`. |
