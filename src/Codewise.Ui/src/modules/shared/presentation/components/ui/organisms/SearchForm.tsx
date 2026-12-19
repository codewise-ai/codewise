import { useEffect, useState } from "react";

import { PageSizeSelector } from "../molecules/PageSizeSelector";

interface SearchFormProps {
  searchTerm: string;
  onSearchChange?: (value: string) => void;
  onSubmit: (value: string) => void;
  placeholder?: string;
  disabled?: boolean;
  className?: string;
  submitText?: string;
  showSubmitButton?: boolean;
  showClearButton?: boolean;
  onClear?: () => void;
  pageSize?: number;
  onPageSizeChange?: (pageSize: number) => void;
  showPageSize?: boolean;
  pageSizeOptions?: number[];
}

export const SearchForm = ({
  searchTerm,
  onSearchChange,
  onSubmit,
  placeholder = "Search...",
  disabled = false,
  className = "",
  submitText = "Search",
  showSubmitButton = true,
  showClearButton = true,
  onClear,
  pageSize = 10,
  onPageSizeChange,
  showPageSize = false,
  pageSizeOptions = [5, 10, 25, 50],
}: SearchFormProps) => {
  const [internalValue, setInternalValue] = useState(searchTerm);

  useEffect(() => {
    setInternalValue(searchTerm);
  }, [searchTerm]);

  const handleChange = (value: string) => {
    setInternalValue(value);
    onSearchChange?.(value);
  };

  return (
    <div className={className}>
      <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
        <form
          onSubmit={(e) => {
            e.preventDefault();
            onSubmit(internalValue);
          }}
          className="flex flex-1 items-center gap-2"
        >
          <input
            key="search-input"
            type="text"
            placeholder={placeholder}
            value={internalValue}
            onChange={(e) => handleChange(e.target.value)}
            disabled={disabled}
            autoComplete="off"
            aria-label={placeholder}
            className="h-7 w-full flex-1 rounded-lg border border-line bg-panel-2 px-2.5 text-[10.5px] text-ink placeholder:text-dim focus:border-brand/60 focus:outline-none"
          />
          {showSubmitButton && (
            <button
              type="submit"
              disabled={disabled}
              aria-label={submitText}
              className="inline-flex h-7 shrink-0 items-center rounded-lg bg-brand px-2.5 text-[10.5px] font-semibold text-[color:var(--cw-accent-ink)] transition hover:brightness-105 disabled:opacity-40"
            >
              {submitText}
            </button>
          )}
          {showClearButton && onClear && (
            <button
              type="button"
              onClick={() => {
                setInternalValue("");
                onClear();
              }}
              disabled={disabled}
              aria-label="Clear search"
              className="inline-flex h-7 shrink-0 items-center rounded-lg border border-line px-2.5 text-[10.5px] font-semibold text-muted transition hover:text-ink disabled:opacity-40"
            >
              Clear
            </button>
          )}
        </form>
        {showPageSize && onPageSizeChange && (
          <PageSizeSelector
            pageSize={pageSize}
            onPageSizeChange={onPageSizeChange}
            options={pageSizeOptions}
            disabled={disabled}
          />
        )}
      </div>
    </div>
  );
};
