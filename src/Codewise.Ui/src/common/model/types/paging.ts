export interface PagingOptions {
  pageIndex?: number;
  pageSize?: number;
}
export interface PageResult<T> {
  items: T[];
  totalItemsCount: number;
  pageIndex: number;
  pageSize: number;
}
