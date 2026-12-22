import type { ArchitectureCatalogDto } from "../../application/model/dtos/architecture-design";

export type PathTokenKind = "text" | "boundary" | "component" | "placeholder";

export interface PathToken {
  kind: PathTokenKind;
  text: string;
}

export interface TreeEntry {
  id: string;
  name: string;
  layerId: string;
  layerName: string;
}

export interface TreeFileNode {
  kind: "file";
  key: string;
  name: string;
  path: string;
  tokens: PathToken[];
  entries: TreeEntry[];
}

export type StandardBoundaryId = "shared" | "composition";

export interface TreeDirNode {
  kind: "dir";
  key: string;
  name: string;
  path: string;
  tokens: PathToken[];
  boundary: StandardBoundaryId | null;
  count: number;
  children: TreeNode[];
}

export type TreeNode = TreeDirNode | TreeFileNode;

export interface ComponentTypeTreeModel {
  layersCount: number;
  totalTypes: number;
  matchedTypes: number;
  filtered: boolean;
  nodes: TreeNode[];
}

/** Literal folders that stand for the two reserved boundaries. */
const STANDARD_BOUNDARY_BY_DIR: Record<string, StandardBoundaryId> = {
  shared: "shared",
  wiring: "composition",
};

const EXPRESSION_PATTERN = /\{\{([\s\S]*?)\}\}/g;

function tokenFromExpression(raw: string): PathToken {
  const expression = raw.trim();
  if (/\bboundaryId\b/.test(expression)) {
    return { kind: "boundary", text: "{boundary}" };
  }
  if (/\bcomponentId\b/.test(expression)) {
    return { kind: "component", text: "{component}" };
  }

  const placeholder = expression.match(/placeholders\[["']([^"']+)["']\]/);
  if (placeholder) {
    return { kind: "placeholder", text: `{${placeholder[1]}}` };
  }

  const variable = expression.match(/(?:^|[.\s])([A-Za-z_][A-Za-z0-9_]*)\s*$/);
  if (variable) {
    return { kind: "placeholder", text: `{${variable[1]}}` };
  }

  return { kind: "placeholder", text: `{${expression}}` };
}

/**
 * Splits a component type path template into path segments. Template expressions become
 * path tokens: boundary placeholders stay `{boundary}`, component placeholders become
 * `{component}`, and every other placeholder is kept by name.
 */
export function tokenizePathTemplate(
  template: string | null | undefined,
): PathToken[][] {
  const source = (template ?? "").trim();
  if (source.length === 0) {
    return [[{ kind: "placeholder", text: "{no template}" }]];
  }

  const segments: PathToken[][] = [[]];
  const appendText = (value: string): void => {
    const parts = value.split("/");
    parts.forEach((part, index) => {
      if (index > 0) {
        segments.push([]);
      }
      if (part.length > 0) {
        segments[segments.length - 1].push({ kind: "text", text: part });
      }
    });
  };

  let cursor = 0;
  EXPRESSION_PATTERN.lastIndex = 0;
  let match: RegExpExecArray | null;
  while ((match = EXPRESSION_PATTERN.exec(source)) !== null) {
    appendText(source.slice(cursor, match.index));
    segments[segments.length - 1].push(tokenFromExpression(match[1]));
    cursor = EXPRESSION_PATTERN.lastIndex;
  }
  appendText(source.slice(cursor));

  if (segments.length > 1 && segments[segments.length - 1].length === 0) {
    segments.pop();
  }

  return segments;
}

interface MutableFile {
  name: string;
  tokens: PathToken[];
  path: string;
  entries: TreeEntry[];
}

interface MutableDir {
  name: string;
  tokens: PathToken[];
  path: string;
  boundary: StandardBoundaryId | null;
  dirs: Map<string, MutableDir>;
  files: Map<string, MutableFile>;
  count: number;
}

function createDir(
  name: string,
  tokens: PathToken[],
  path: string,
): MutableDir {
  return {
    name,
    tokens,
    path,
    boundary: STANDARD_BOUNDARY_BY_DIR[name] ?? null,
    dirs: new Map(),
    files: new Map(),
    count: 0,
  };
}

function segmentName(tokens: PathToken[]): string {
  return tokens.map((token) => token.text).join("");
}

function compareNames(left: string, right: string): number {
  return left.localeCompare(right, "en", { sensitivity: "base", numeric: true });
}

function compareDirs(left: MutableDir, right: MutableDir): number {
  const leftPlaceholder = left.name.startsWith("{") ? 0 : 1;
  const rightPlaceholder = right.name.startsWith("{") ? 0 : 1;
  if (leftPlaceholder !== rightPlaceholder) {
    return leftPlaceholder - rightPlaceholder;
  }
  return compareNames(left.name, right.name);
}

function toTreeNodes(dir: MutableDir): TreeNode[] {
  const dirs: TreeDirNode[] = [...dir.dirs.values()]
    .sort(compareDirs)
    .map((child) => ({
      kind: "dir",
      key: `d:${child.path}`,
      name: child.name,
      path: child.path,
      tokens: child.tokens,
      boundary: child.boundary,
      count: child.count,
      children: toTreeNodes(child),
    }));

  const files: TreeFileNode[] = [...dir.files.values()]
    .sort((left, right) => compareNames(left.name, right.name))
    .map((file) => ({
      kind: "file",
      key: `f:${file.path}`,
      name: file.name,
      path: file.path,
      tokens: file.tokens,
      entries: [...file.entries].sort(
        (left, right) =>
          left.layerId.localeCompare(right.layerId) ||
          left.id.localeCompare(right.id),
      ),
    }));

  return [...dirs, ...files];
}

/**
 * Builds the workspace-root address tree of an architecture's component types from their
 * path templates. Layer labels travel with each entry; boundary placeholders remain
 * `{boundary}`, while literal standard-boundary folders (`shared`, `wiring` = composition)
 * mark their directory.
 */
export function buildComponentTypeTree(
  layers: ArchitectureCatalogDto["layers"],
  filter: string,
): ComponentTypeTreeModel {
  const term = filter.trim().toLowerCase();
  const root = createDir("", [], "");
  let totalTypes = 0;

  layers.forEach((layer) => {
    layer.componentTypes.forEach((type) => {
      totalTypes += 1;
      const segments = tokenizePathTemplate(type.filePathTemplate);
      const names = segments.map(segmentName);
      const path = names.join("/");
      const haystack =
        `${type.id} ${type.name} ${layer.id} ${layer.name} ${path}`.toLowerCase();
      if (term.length > 0 && !haystack.includes(term)) {
        return;
      }

      root.count += 1;
      let dir = root;
      const lastIndex = segments.length - 1;
      segments.forEach((tokens, index) => {
        const name = names[index];
        if (index === lastIndex) {
          let file = dir.files.get(name);
          if (!file) {
            file = { name, tokens, path, entries: [] };
            dir.files.set(name, file);
          }
          file.entries.push({
            id: type.id,
            name: type.name,
            layerId: layer.id,
            layerName: layer.name,
          });
          return;
        }

        let child = dir.dirs.get(name);
        if (!child) {
          const childPath = dir.path.length > 0 ? `${dir.path}/${name}` : name;
          child = createDir(name, tokens, childPath);
          dir.dirs.set(name, child);
        }
        child.count += 1;
        dir = child;
      });
    });
  });

  return {
    layersCount: layers.length,
    totalTypes,
    matchedTypes: root.count,
    filtered: term.length > 0,
    nodes: toTreeNodes(root),
  };
}

/** Keys of every directory currently in the tree, for Collapse all / Expand all. */
export function collectDirectoryKeys(nodes: TreeNode[]): string[] {
  const keys: string[] = [];
  const visit = (items: TreeNode[]): void => {
    items.forEach((node) => {
      if (node.kind !== "dir") {
        return;
      }
      keys.push(node.key);
      visit(node.children);
    });
  };
  visit(nodes);
  return keys;
}
