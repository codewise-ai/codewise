export interface PageSizeSelectorProps {
  pageSize: number;
  onPageSizeChange: (value: number) => void;
  options?: number[];
  disabled?: boolean;
}

export const PageSizeSelector = ({
  pageSize,
  onPageSizeChange,
  options = [5, 10, 25, 50],
  disabled = false,
}: PageSizeSelectorProps) => (
  <div className="flex items-center gap-1.5">
    <label className="text-[9.5px] text-dim">Show:</label>
    <select
      className="h-7 rounded-lg border border-line bg-panel-2 px-1.5 text-[10.5px] text-muted focus:border-brand/60 focus:outline-none"
      value={pageSize}
      onChange={(e) => onPageSizeChange(Number(e.target.value))}
      disabled={disabled}
      aria-label="Items per page"
    >
      {options.map((option) => (
        <option key={option} value={option}>
          {option}
        </option>
      ))}
    </select>
    <span className="text-[9.5px] text-dim">per page</span>
  </div>
);
