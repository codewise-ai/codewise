# Placeholder: operations

Aggregate behavior as ordered code blocks.

- value type: `record`, many
- field `text` (text, required): the complete member block, including its
  own indentation and internal line breaks
- stored as a YAML sequence in `placeholdervalues/operations.yaml`; each item is
  a literal block scalar (`|`) so the code keeps its own indentation

The template inserts each block and separates consecutive blocks with one
blank line; it does not re-indent or transform the code. Keeping behavior
in data is what lets one generic type describe any aggregate, while the
rendered file stays identical to the source that the agent maintains.