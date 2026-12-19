import { PageResult } from "../model/types/paging";

/**
 * Options for paginating an array of items.
 */
export interface PaginateOptions<T> {
  /** 1-based page index */
  pageIndex: number;
  /** Number of items per page */
  pageSize: number;
  /** Field name of T to sort by */
  sortField?: keyof T;
  /** Sort direction: 'asc' or 'desc' */
  sortDir?: "asc" | "desc";
}

/**
 * Returns a paginated and optionally sorted subset of items.
 */
export function paginate<T extends Record<string, any>>(
  items: T[],
  options: PaginateOptions<T>,
): PageResult<T> {
  const { pageIndex, pageSize, sortField, sortDir = "asc" } = options;

  // Clone array to avoid side effects
  let processed = [...items];

  // Sort if requested
  if (sortField) {
    processed.sort((a, b) => {
      const aValue = a[sortField];
      const bValue = b[sortField];

      if (aValue == null && bValue == null) return 0;
      if (aValue == null) return 1;
      if (bValue == null) return -1;

      if (aValue < bValue) {
        return sortDir === "desc" ? 1 : -1;
      }
      if (aValue > bValue) {
        return sortDir === "desc" ? -1 : 1;
      }
      return 0;
    });
  }

  const totalItemsCount = processed.length;
  const start = (pageIndex - 1) * pageSize;
  const end = start + pageSize;

  const paginatedItems = processed.slice(start, end);

  return {
    items: paginatedItems,
    totalItemsCount,
    pageIndex,
    pageSize,
  };
}
