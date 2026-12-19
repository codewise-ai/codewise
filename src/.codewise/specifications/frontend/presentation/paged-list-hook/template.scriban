import { useMemo, useState } from "react";
import { useStore } from "zustand";

import {
  createPagedListStore,
  defaultPageSize,
} from "@/common/stores/paged-list-logic";
import { paginate } from "@/common/services/paginate";

/**
 * Presentation hook over a client-side paged list store, mirroring the Lexoria
 * `usePassagesListLogic` wiring: paging actions delegate to the store, the
 * template receives `SearchForm` + list + `Pagination` props.
 *
 * The current page is derived from `items` during render. It is never copied
 * into the store, because a component that both produces `items` and subscribes
 * to the store would then re-derive them on every store update and loop.
 */
export function usePagedListLogic<T extends Record<string, any>>(
  items: T[],
  options?: {
    filter?: (item: T, term: string) => boolean;
  },
) {
  // One store instance per mounted list.
  const [store] = useState(() => createPagedListStore<T>(options));
  const state = useStore(store);

  const pageResult = useMemo(() => {
    const needle = state.searchTerm.trim().toLowerCase();
    const filtered = needle
      ? items.filter((item) => state.matches(item, needle))
      : items;

    const pageSize = state.pagingOptions.pageSize ?? defaultPageSize;
    const pageIndex = state.pagingOptions.pageIndex ?? 1;
    // A page-size change resets to page 1; clamp against a stale page index.
    const clamped = Math.max(
      1,
      Math.min(pageIndex, Math.max(1, Math.ceil(filtered.length / pageSize))),
    );

    return paginate(filtered, { pageIndex: clamped, pageSize });
  }, [items, state.searchTerm, state.pagingOptions, state.matches]);

  const onPageSizeChange = (newPageSize: number) => {
    store.getState().setPagingOptions({ pageSize: newPageSize });
  };

  const onPageChange = (newPageIndex: number) => {
    store.getState().setPagingOptions({ pageIndex: newPageIndex });
  };

  return useMemo(
    () => ({
      searchTerm: state.searchTerm,
      pagingOptions: state.pagingOptions,
      pageResult,
      setSearchTerm: (term: string) => store.getState().setSearchTerm(term),
      onPageSizeChange,
      onPageChange,
    }),
    // eslint-disable-next-line react-hooks/exhaustive-deps
    [state.searchTerm, state.pagingOptions, pageResult, store],
  );
}

export { defaultPageSize };
