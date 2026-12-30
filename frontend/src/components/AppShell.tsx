import { useEffect, useRef, type ReactNode } from "react";
import { Gamepad2, LayoutDashboard, SlidersHorizontal, Settings2 } from "lucide-react";

export type AppPage = "dashboard" | "mapping" | "settings";

interface AppShellProps {
  children: ReactNode;
  page: AppPage;
  onNavigate(page: AppPage): void;
}

export function AppShell({ children, page, onNavigate }: AppShellProps) {
  const bodyRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (bodyRef.current) bodyRef.current.scrollTop = 0;
  }, [page]);

  return (
    <div className="app-shell">
      <header className="topbar">
        <div className="brand">
          <span className="brand-mark" aria-hidden="true"><Gamepad2 size={17} /></span>
          <span className="brand-copy">
            <strong>VibeController</strong>
            <span>Controllers for AI agents</span>
          </span>
        </div>
        <nav className="main-nav" aria-label="主导航">
          <button type="button" data-active={page === "dashboard"} onClick={() => onNavigate("dashboard")}><LayoutDashboard size={15}/>状态</button>
          <button type="button" data-active={page === "mapping"} onClick={() => onNavigate("mapping")}><SlidersHorizontal size={15}/>映射</button>
          <button type="button" data-active={page === "settings"} onClick={() => onNavigate("settings")}><Settings2 size={15}/>设置</button>
        </nav>
        <div className="topbar-actions" />
      </header>
      <div ref={bodyRef} className="app-body" data-page={page}>
        {children}
      </div>
    </div>
  );
}
