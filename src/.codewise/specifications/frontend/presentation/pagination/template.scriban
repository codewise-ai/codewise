import type { ReactNode } from "react";

import { cn } from "../../../utils/cn";

type PaginationProps = {
  currentPage: number;
  pageSize: number;
  totalItemsCount: number;
  onPageChange: (page: number) => void;
  visiblePages?: number;
  disabled?: boolean;
  className?: string;
  children?: ReactNode;
};

export const Pagination = ({
  currentPage,
  pageSize,
  totalItemsCount,
  onPageChange,
  visiblePages = 5,
  disabled = false,
  className = "",
}: PaginationProps) => {
  const totalPages = Math.ceil(totalItemsCount / pageSize);
  if (totalPages <= 1) return null;

  const startPage = Math.max(1, currentPage - Math.floor(visiblePages / 2));
  const endPage = Math.min(totalPages, startPage + visiblePages - 1);
  const pages: number[] = [];
  for (let i = startPage; i <= endPage; i++) {
    pages.push(i);
  }

  return (
    <div
      className={cn(
        "flex flex-wrap items-center justify-between gap-2 rounded-lg border border-line bg-panel px-3 py-2",
        className,
      )}
    >
      <span className="text-[9.5px] text-dim">
        {totalItemsCount} items · page {currentPage} of {totalPages}
      </span>
      <div className="join">
        {/* Previous button */}
        <button
          type="button"
          className="join-item h-7 rounded-l-lg border border-line bg-panel-2 px-2 text-[11px] font-semibold text-muted transition hover:text-ink disabled:opacity-40"
          onClick={() => onPageChange(Math.max(1, currentPage - 1))}
          disabled={currentPage === 1 || disabled}
          aria-label="Previous page"
        >
          «
        </button>

        {/* First page and leading ellipsis */}
        {startPage > 1 && (
          <>
            <button
              type="button"
              className="join-item h-7 border-y border-line bg-panel-2 px-2 text-[11px] font-semibold text-muted transition hover:text-ink"
              onClick={() => onPageChange(1)}
              disabled={disabled}
              aria-label="Go to page 1"
            >
              1
            </button>
            {startPage > 2 && (
              <span
                className="join-item h-7 border-y border-line bg-panel-2 px-2 text-[11px] leading-7 text-dim"
                aria-label="More pages"
              >
                …
              </span>
            )}
          </>
        )}

        {/* Visible page buttons */}
        {pages.map((pageNum) => (
          <button
            key={pageNum}
            type="button"
            className={cn(
              "join-item h-7 border-y border-line px-2.5 text-[11px] font-semibold transition",
              pageNum === currentPage
                ? "bg-brand text-[color:var(--cw-accent-ink)]"
                : "bg-panel-2 text-muted hover:text-ink",
            )}
            onClick={() => onPageChange(pageNum)}
            disabled={disabled}
            aria-label={`Go to page ${pageNum}`}
            aria-current={pageNum === currentPage ? "page" : undefined}
          >
            {pageNum}
          </button>
        ))}

        {/* Trailing ellipsis and last page */}
        {endPage < totalPages && (
          <>
            {endPage < totalPages - 1 && (
              <span
                className="join-item h-7 border-y border-line bg-panel-2 px-2 text-[11px] leading-7 text-dim"
                aria-label="More pages"
              >
                …
              </span>
            )}
            <button
              type="button"
              className="join-item h-7 border-y border-line bg-panel-2 px-2 text-[11px] font-semibold text-muted transition hover:text-ink"
              onClick={() => onPageChange(totalPages)}
              disabled={disabled}
              aria-label={`Go to page ${totalPages}`}
            >
              {totalPages}
            </button>
          </>
        )}

        {/* Next button */}
        <button
          type="button"
          className="join-item h-7 rounded-r-lg border border-line bg-panel-2 px-2 text-[11px] font-semibold text-muted transition hover:text-ink disabled:opacity-40"
          onClick={() => onPageChange(Math.min(totalPages, currentPage + 1))}
          disabled={currentPage === totalPages || disabled}
          aria-label="Next page"
        >
          »
        </button>
      </div>
    </div>
  );
};
