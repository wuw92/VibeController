import { ArrowRight, Bluetooth, Crosshair, Pause, Play, Radio, Unplug } from "lucide-react";
import type { RuntimeStatePayload } from "../app/types";
import { getControllerPresentation } from "../app/controllerPresentation";
import { ControllerVisual } from "../components/ControllerVisual";
import { RecentAction } from "../components/RecentAction";
import { StatusPill } from "../components/StatusPill";
import { executionPresentation } from "../app/executionPresentation";
import { mappingLabel } from "../app/mappingActions";

interface DashboardProps {
  state: RuntimeStatePayload;
  onToggleMapping(enabled: boolean): void;
  onToggleTestMode?(enabled: boolean): void;
  onOpenMappings?(): void;
  onSelectControl?(control: string): void;
}

export function Dashboard({ state, onToggleMapping, onToggleTestMode, onOpenMappings, onSelectControl }: DashboardProps) {
  const connected = state.connectionState === "connected";
  const execution = executionPresentation(state);
  const controllerType = state.configuration?.controllerType ?? "xbox";
  const presentation = getControllerPresentation(controllerType);

  const app = state.configuration?.activeApp;
  const mappings = { ...state.configuration?.mappings, ...(app && state.configuration?.overrides?.[app]) };
  const quickControls = presentation.controls.filter(({ key }) => mappings[key] && mappings[key] !== "none").slice(0, 6);
  return (
    <main className="dashboard">
      <div className="dashboard-heading">
        <div>
          <h1>设备状态</h1>
          <p className="subtitle">
            {app ? `应用覆盖 · ${app}.exe` : presentation.subtitle}
          </p>
        </div>
        <div className="status-row" aria-label="运行状态">
          <StatusPill tone={connected ? "success" : "danger"}>
            {connected ? presentation.connectedLabel : "手柄未连接"}
          </StatusPill>
          <StatusPill tone={execution.tone}>{execution.label}</StatusPill>
        </div>
      </div>

      <div className="dashboard-grid">
        <section
          className="controller-card"
          data-disconnected={!connected}
          aria-label="设备实时状态"
        >
          <div className="controller-meta">
            <span>{presentation.name}</span>
            <span>{controllerType === "tclRc901a"
              ? `Windows HID · 数据包 ${state.packetNumber}`
              : `控制器 ${state.controllerIndex + 1} · 数据包 ${state.packetNumber}`}</span>
          </div>
          <ControllerVisual controllerType={controllerType} controls={state.controls} onSelectControl={onSelectControl} />
          {!connected && (
            <div className="disconnect-overlay">
              <Unplug size={22} aria-hidden="true" />
              <strong>等待 {presentation.waitingName}</strong>
              <p>连接后会自动恢复，无需重新配置</p>
            </div>
          )}
        </section>

        <aside className="side-stack">
          <section className="side-card">
            <div className="side-card-label">
              <span>映射控制</span>
              {connected ? <Bluetooth size={15} /> : <Radio size={15} />}
            </div>
            <div className="control-buttons">
              <button className={state.mappingEnabled ? "quiet-button" : "primary-button"} type="button" onClick={() => onToggleMapping(!state.mappingEnabled)}>
                {state.mappingEnabled ? <Pause size={15} /> : <Play size={15} />}
                {state.mappingEnabled ? "暂停映射" : "启用映射"}
              </button>
              {onToggleTestMode && <button className="quiet-button" type="button" onClick={() => onToggleTestMode(!state.testMode)}><Crosshair size={15}/>{state.testMode ? "退出测试" : "测试输入"}</button>}
            </div>
          </section>

          <section className="side-card">
            <div className="side-card-label"><span>最近输入</span></div>
            <RecentAction action={state.lastAction} recent={state.recentAction} />
          </section>

          <section className="side-card">
            <div className="side-card-label"><span>当前快捷操作</span><span>{app ?? "全局"}</span></div>
            <div className="control-list">
              {!state.configuration && <p>等待主机配置</p>}
              {quickControls.map(({ key, keycap }) => {
                return <div className="control-row" key={key}>
                  <span className="keycap">{keycap}</span>
                  <span className="control-row-description">{mappingLabel(mappings[key])}</span>
                </div>;
              })}
            </div>
            {onOpenMappings && <button className="quiet-button mapping-link" type="button" onClick={onOpenMappings}>查看全部映射<ArrowRight size={14}/></button>}
          </section>
        </aside>
      </div>
    </main>
  );
}
