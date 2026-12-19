<!-- model-item-uri: modules/backend/@LAYERS/infrastructure/@COMPONENTTYPES/format-adapters -->
# Value format adapters

## Purpose

Adapters that parse and write stored value formats. YAML is a technical representation; the domain validates the parsed value.

## Path template

Codewise.Infrastructure/Formats/{{ cw.pascal_case componentId }}.cs

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `summary` | `text` | Adapter documentation. |
| `format` | `text` | Name of the stored representation format. |
| `operations` | `record`, many | Named adapter operations: `name`, `description`, `input`, `result`, `text`. |
