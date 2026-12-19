/** Canonical Codewise model identifier: lowercase kebab-case (e.g. domain-entity). */
export const IDENTIFIER_PATTERN = /^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$/;

export const IDENTIFIER_MESSAGE =
  "Use lowercase letters and digits separated by single dashes (for example, domain-entity).";
