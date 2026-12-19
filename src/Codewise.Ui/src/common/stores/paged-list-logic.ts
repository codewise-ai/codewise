import { createStore, type StoreApi } from "zustand/vanilla";

import type { PagingOptions } from "@/common/model/types/paging";

/**
 * Client-side paging store, mirroring the Lexoria list-store pattern
 * (`passages-list-logic`): only the real UI state (`searchTerm` and
 * `pagingOptions`) lives here. The page slice is *derived* from the items by the
 * presentation hook and is deliberately not stored: copying derived data into a
 * store that the same component subscribes to creates a render/effect feedback
 * loop whenever the items are not referentially stable.
 */
export interface PagedListStore<T extends Record<string, any>> {
  searchTerm: string;
  pagingOptions: PagingOptions;

  /**
   * The search matcher, captured when the list mounts. The hook reads it to
   * derive the current page without re-creating a store or a callback.
   */
  matches: (item: T, term: string) => boolean;

  setSearchTerm: (term: string) => void;
  setPagingOptions: (options: Partial<PagingOptions>) => void;
}

export const defaultPageSize = 10;

export function createPagedListStore<T extends Record<string, any>>(options?: {
  /** Case-insensitive match for the search term; defaults to the item's name. */
  filter?: (item: T, term: string) => boolean;
}): StoreApi<PagedListStore<T>> {
  const matches =
    options?.filter ??
    ((item, term) =>
      String((item as { name?: string }).name ?? "")
        .toLowerCase()
        .includes(term));

  return createStore<PagedListStore<T>>((set, get) => ({
    searchTerm: "",
    pagingOptions: { pageIndex: 1, pageSize: defaultPageSize },
    matches,

    setSearchTerm: (term) => {
      set({
        searchTerm: term,
        pagingOptions: { ...get().pagingOptions, pageIndex: 1 },
      });
    },
    setPagingOptions: (options) => {
      const resetsToFirstPage = options.pageSize !== undefined;
      set((state) => ({
        pagingOptions: {
          ...state.pagingOptions,
          ...options,
          pageIndex: resetsToFirstPage
            ? 1
            : (options.pageIndex ?? state.pagingOptions.pageIndex),
        },
      }));
    },
  }));
}
