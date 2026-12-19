export interface SortingOptions<T> {
  sortField?: keyof T;
  sortOrder?: "asc" | "desc";
}
