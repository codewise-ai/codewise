import ReactMarkdown, { type Components } from "react-markdown";

const components: Components = {
  h1: ({ children }) => (
    <h2 className="mt-4 mb-2 text-[15px] font-semibold text-ink first:mt-0">
      {children}
    </h2>
  ),
  h2: ({ children }) => (
    <h3 className="mt-4 mb-2 text-[13px] font-semibold text-ink first:mt-0">
      {children}
    </h3>
  ),
  h3: ({ children }) => (
    <h4 className="mt-3 mb-1.5 text-[12px] font-semibold text-ink first:mt-0">
      {children}
    </h4>
  ),
  p: ({ children }) => <p className="my-2 leading-relaxed">{children}</p>,
  ul: ({ children }) => (
    <ul className="my-2 list-disc space-y-1 pl-4">{children}</ul>
  ),
  ol: ({ children }) => (
    <ol className="my-2 list-decimal space-y-1 pl-4">{children}</ol>
  ),
  li: ({ children }) => <li className="leading-relaxed">{children}</li>,
  strong: ({ children }) => (
    <strong className="font-semibold text-ink">{children}</strong>
  ),
  a: ({ children, href }) => (
    <a href={href} className="text-brand underline underline-offset-2">
      {children}
    </a>
  ),
  blockquote: ({ children }) => (
    <blockquote className="my-2 border-l-2 border-brand/40 pl-3 text-dim">
      {children}
    </blockquote>
  ),
  pre: ({ children }) => (
    <pre className="my-2 overflow-x-auto rounded-lg border border-line bg-canvas-2 p-3 text-[10.5px] leading-relaxed">
      {children}
    </pre>
  ),
  code: ({ className, children }) => (
    <code
      className={
        className
          ? `font-mono text-[10.5px] ${className}`
          : "rounded bg-soft px-1 py-0.5 font-mono text-[10.5px]"
      }
    >
      {children}
    </code>
  ),
  hr: () => <hr className="my-4 border-line-2" />,
};

export function MarkdownView({ content }: { content: string }) {
  return (
    <div className="text-[11.5px] leading-relaxed text-muted">
      <ReactMarkdown components={components}>{content}</ReactMarkdown>
    </div>
  );
}
