# Semantic placeholders

> Part of the canonical guide [`component-construction.md`](component-construction.md).

## The rule

A placeholder is a **semantic unit of the domain**, not a member of the target
programming language.

The template owns code structure. Placeholders own meaning.

Do not create placeholders for:

- private fields and backing fields;
- read-only collection views;
- getters and setters;
- helper methods that only implement another rule;
- arbitrary blocks of member code;
- one placeholder per C# or TypeScript member.

Those are implementation details. The template generates them from the semantic
units below.

## When something is a placeholder

A concept belongs in a placeholder when it has:

- a name in the domain language;
- a meaning that can change independently of code formatting;
- a definition that does not depend on C#, TypeScript, or another target
  language;
- an invariant, relation, behavior, or owned part that the model needs to
  express.

If two values always change together and only mean “more code”, they are one
semantic unit, not two placeholders.

## Semantic unit catalog

| Unit | Meaning | Typical generated code |
|---|---|---|
| `identity` | What makes the concept itself | identity field/property |
| `state` | Domain attributes that describe the concept | scalar property |
| `relation` | Reference to another model concept | reference property |
| `part` | Owned or referenced collection of model concepts | backing collection + read-only view + lookup helpers |
| `construction` | How the concept is created | constructor signature and base call |
| `rule` | An invariant or validation policy | validation method or guard helper |
| `operation` | A state-changing domain behavior | public/internal method |
| `query` | A domain read operation | lookup method |

The first five are data-shaped. The last three carry behavior. A behavior may
contain an implementation body, but the placeholder is the **named semantic
unit**, not an anonymous code block.

## Example: Module

Semantic units:

- parts: layers, boundaries, capability types;
- relations: layer dependencies, boundary dependencies;
- rules: unique layer ids, at most one Bottom, at most one Top, acyclic
  dependencies, unique component ids, valid boundary references;
- queries: find layer, find component type, find component, find boundary,
  find capability type;
- operations: add layer, update layer, add boundary, update boundary, write
  capability, validate.

Not placeholders:

- `_layers`, `_boundaries`, `_capabilityTypes`;
- `Layers`, `Boundaries`, `CapabilityTypes`;
- `EnsureLayerKindAvailable`, `ValidateLayerDependencies`;
- any one-off `private` helper.

The template generates those from the parts and rules.

Aggregate roots use the same semantic units. For `Architecture`, `modules` and
`features` are `parts`; the `Find*`/`Get*`/`Resolve*` members are `queries`;
`Validate*`/`Ensure*` members are `rules`; and mutating `Add*`/`Update*`/
`Write*`/`Set*` members are `operations`.

Value objects follow the same principle through three construction semantics:

- **value object records** expose their value components and named behaviors;
- **constructed value objects** expose `construction`, value `components`, and
  named behaviors;
- **vocabularies** expose their value set, parse aliases, and wire values.

Private fields, accessors, parse helpers, and validation helpers are generated
from those units.

## Applying the rule

Before declaring a placeholder, ask:

1. Does the domain language have a name for it?
2. Does changing it change domain meaning?
3. Would the same concept exist in another implementation language?
4. Is it a unit of identity, state, relation, part, construction, rule,
   operation, or query?

If the answer is “it is just a field/property/method shape”, do not model it as
a placeholder. Put the meaning in the closest semantic unit and let the template
generate the code.
