# Placeholder: collections

Root collections of the aggregate, one record per collection.

- value type: `record`, many
- fields:
  - `field` (text, required): private field name, e.g. `_modules`
  - `property` (text, required): read-only property, e.g. `Modules`
  - `element_type` (text, required): element type, e.g. `Module`
  - `initializer` (text, required): field initializer, e.g. `[]`
- stored as a YAML sequence in `placeholdervalues/collections.yaml`

Field and property are emitted in declaration order. The template assumes
`System.Collections.Generic` is available through implicit usings.