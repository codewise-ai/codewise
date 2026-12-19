<!-- model-item-uri: modules/backend/@LAYERS/model/@COMPONENTTYPES/constructed-value-objects -->
# Constructed value objects (semantic component type)

Value objects with an explicit constructor, validation/normalization, private
setup, and factory or conversion behaviors. The template generates the record
shell; semantic units describe construction, value components, and behaviors.

## Path template

```scriban
Codewise.Model/{{ cw.pascal_case boundaryId }}/ValueObjects/{{ cw.pascal_case componentId }}.cs
```

## Placeholders

| Placeholder | Shape | Meaning |
|---|---|---|
| `usings` | `text` | Optional using directives including their blank line. |
| `summary` | `text` | Class documentation. |
| `namespace` | `text` | Target namespace. |
| `shape` | `text` | `record` or `record-struct`. |
| `construction` | `record` | `prefix`, `access`, `parameters`, `body`. |
| `components` | `record`, many | Value components: `name`, `type`, `declaration_suffix`. |
| `behaviors` | `record`, many | Named operations, queries, and rules. |

`prefix` carries private setup required by construction; `body` carries the
constructor implementation. Behaviors carry factories (`Create`, `TryCreate`,
`Parse`), conversions (`ToString`), queries (`DisplayName`), and rules
(`IsValid`, `Normalize`).

## Components

| Component id | File |
|---|---|
| `source-file` | `SourceFile.cs` |
| `component-placeholder` | `ComponentPlaceholder.cs` |
| `component-type-uri` | `ComponentTypeUri.cs` |
| `identifier-segment` | `IdentifierSegment.cs` |
| `template-member-name` | `TemplateMemberName.cs` |
| `placeholder-field` | `PlaceholderField.cs` |
