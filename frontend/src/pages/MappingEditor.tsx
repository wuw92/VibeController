import { useState } from "react";
import { RotateCcw } from "lucide-react";
import { actionOptions, axes, mappingLabel } from "../app/mappingActions";
import { getControllerPresentation } from "../app/controllerPresentation";
import type { AutoSaveStatus, RuntimeConfiguration } from "../app/types";
import { AutoSaveFeedback } from "../components/AutoSaveFeedback";
import { ShortcutRecorder } from "../components/ShortcutRecorder";

interface MappingEditorProps {
  configuration?: RuntimeConfiguration;
  onSave(app: string, changes: Record<string, string>): void;
  onReset(app: string, control?: string): void;
  undoResetApp?: string;
  onUndoReset?(): void;
  saveStatus?: Record<string, AutoSaveStatus>;
}

function ProcessField({ label, initial = "", submit, onSubmit }: {
  label: string; initial?: string; submit: string; onSubmit(name: string): void;
}) {
  const [value, setValue] = useState(initial);
  const name = value.trim().toLowerCase().replace(/\.exe$/, "").trim();
  const valid = name && !/[\\/:*?"<>|]/.test(name) && !/^\.+$/.test(name);
  return <form className="process-field" onSubmit={(event) => {
    event.preventDefault();
    if (valid) onSubmit(name);
  }}>
    <label className="field-stack"><span>{label}</span>
      <input placeholder="例如 notepad.exe" value={value} onChange={(event) => setValue(event.target.value)} />
    </label>
    <button className="quiet-button" disabled={!valid}>{submit}</button>
    {value && !valid && <small role="alert">请输入进程名，不含路径。</small>}
  </form>;
}

function Binding({ control, action, save }: { control: string; action: string; save(value: string): void }) {
  const [draft, setDraft] = useState<string>();
  const shortcut = action.startsWith("shortcut:") ? action.slice(9) : "";
  const process = action.startsWith("activate:") ? action.slice(9) : "";
  const kind = draft ?? (shortcut ? "keyboardShortcut" : process ? "activate" : action);
  const commit = (value: string) => { setDraft(undefined); save(value); };
  return <>
    <label className="field-stack"><span>绑定操作</span>
      <select value={kind} onChange={({ target: { value } }) => {
        if (value === "keyboardShortcut" || value === "activate") setDraft(value);
        else commit(value);
      }}>
        {actionOptions.filter(([key]) => key === "none" ||
          axes.has(control) === (key === "mouseMove" || key === "mouseScroll"))
          .map(([key, label]) => <option key={key} value={key}>{label}</option>)}
      </select>
    </label>
    {kind === "keyboardShortcut" && <ShortcutRecorder value={shortcut} onChange={(key) => commit(`shortcut:${key}`)} />}
    {kind === "activate" && <ProcessField initial={process} label="目标进程" submit="应用" onSubmit={(name) => commit(`activate:${name}`)} />}
  </>;
}

export function MappingEditor({ configuration, onSave, onReset, saveStatus, undoResetApp, onUndoReset }: MappingEditorProps) {
  const [app, setApp] = useState("");
  const [adding, setAdding] = useState(false);
  const [selected, setSelected] = useState("");
  const presentation = getControllerPresentation(configuration?.controllerType ?? "xbox");
  const { controls } = presentation;
  const current = controls.find(({ key }) => key === selected) ?? controls[0];
  const overrides = configuration?.overrides ?? {};
  const apps = new Set(Object.keys(overrides));
  if (app) apps.add(app);
  const diff = app && Object.hasOwn(overrides, app) ? overrides[app] : {};
  const mappings = { ...configuration?.mappings, ...diff };
  const status = saveStatus?.[`mapping:${app}`];
  const disabled = !configuration || status?.state === "applying";

  return <main className="workspace-page mapping-page">
    <header className="page-heading">
      <div><h1>按键映射</h1><p>全局映射适用于所有窗口。应用只需设置不同的按键。</p></div>
      <div className="page-actions">
        {undoResetApp === app && <button className="quiet-button" disabled={disabled} onClick={onUndoReset}>撤销重置</button>}
        <button className="quiet-button" disabled={disabled || (!!app && Object.keys(diff).length === 0)} onClick={() => onReset(app)}>
          <RotateCcw size={15}/>{app ? "清除应用覆盖" : "重置全局映射"}
        </button>
      </div>
    </header>
    <div className="mapping-toolbar">
      <label className="field-stack"><span>适用范围</span>
        <select value={app} onChange={(event) => { setApp(event.target.value); setAdding(false); }}>
          <option value="">全局</option>
          {[...apps].sort().map((name) => <option value={name} key={name}>{name}.exe</option>)}
        </select>
      </label>
      {adding ? <ProcessField label="应用进程名" submit="选择" onSubmit={(name) => { setApp(name); setAdding(false); }} />
        : <div className="page-actions">
          <button className="quiet-button" disabled={!configuration} onClick={() => setAdding(true)}>添加应用</button>
          {app && <span className="mapping-mode">{Object.keys(diff).length} 个按键已覆盖</span>}
        </div>}
      {adding ? <button className="quiet-button" onClick={() => setAdding(false)}>取消</button> : <AutoSaveFeedback status={status} />}
    </div>
    {!configuration && <p role="status">等待主机配置；映射编辑暂不可用。</p>}
    <fieldset className="editor-grid" disabled={!configuration}>
      <section className="mapping-list" aria-label={`${presentation.statusName}按键列表`}>
        {controls.map(({ key, label, keycap }) => <button key={key} aria-label={label} data-selected={current.key === key}
          aria-pressed={current.key === key} onClick={() => setSelected(key)}>
          <span className="keycap">{keycap}</span>
          <span className="mapping-row-body"><strong>{label}</strong><small title={mappingLabel(mappings[key])}>{mappingLabel(mappings[key])}</small></span>
          {app && <span className="mapping-row-shortcut">{diff[key] ? "已覆盖" : "继承"}</span>}
        </button>)}
      </section>
      <section className="inspector-card">
        <div className="inspector-title">
          <h2>{current.label}</h2>
          <button className="quiet-button reset-control" disabled={disabled || (!!app && !diff[current.key])}
            onClick={() => onReset(app, current.key)}>{app ? "恢复全局" : "重置此按键"}</button>
        </div>
        {app && <p className="mapping-mode">全局：{mappingLabel(configuration?.mappings[current.key])}</p>}
        <Binding key={`${app}:${current.key}:${mappings[current.key]}`} control={current.key} action={mappings[current.key] ?? "none"}
          save={(action) => onSave(app, { [current.key]: action })} />
      </section>
    </fieldset>
  </main>;
}
