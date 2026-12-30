import { Fragment, useEffect, useMemo, useRef, useState } from "react";
import { AlertTriangle, RotateCcw } from "lucide-react";
import { actionOptions, axes, mappingLabel } from "../app/mappingActions";
import {
  controlGroupLabels,
  getControllerPresentation,
  type ControlGroup,
} from "../app/controllerPresentation";
import type { AutoSaveStatus, RuntimeConfiguration } from "../app/types";
import { AutoSaveFeedback } from "../components/AutoSaveFeedback";
import { ShortcutRecorder } from "../components/ShortcutRecorder";

interface MappingEditorProps {
  configuration?: RuntimeConfiguration;
  controls?: Record<string, number>;
  initialControl?: string;
  onSave(app: string, changes: Record<string, string>): void;
  onReset(app: string, control?: string): void;
  undoResetApp?: string;
  onUndoReset?(): void;
  onRefreshProcesses?(): void;
  saveStatus?: Record<string, AutoSaveStatus>;
}

const groupOrder: readonly ControlGroup[] = ["primary", "directional", "extra"];
const runtimeControlAliases: Record<string, string> = {
  leftBumper: "leftShoulder",
  rightBumper: "rightShoulder",
};

function ProcessField({ label, initial = "", submit, listId, onSubmit }: {
  label: string; initial?: string; submit: string; listId?: string; onSubmit(name: string): void;
}) {
  const [value, setValue] = useState(initial);
  const name = value.trim().toLowerCase().replace(/\.exe$/, "").trim();
  const valid = name && !/[\\/:*?"<>|]/.test(name) && !/^\.+$/.test(name);
  return <form className="process-field" onSubmit={(event) => {
    event.preventDefault();
    if (valid) onSubmit(name);
  }}>
    <label className="field-stack"><span>{label}</span>
      <input
        list={listId}
        placeholder="输入或选择运行中的进程名"
        value={value}
        onChange={(event) => setValue(event.target.value)}
      />
    </label>
    <button className="quiet-button" disabled={!valid}>{submit}</button>
    {value && !valid && <small role="alert">请输入进程名，不含路径。</small>}
  </form>;
}

function Binding({ control, action, listId, onActivateOpen, onRecordingChange, save }: {
  control: string;
  action: string;
  listId: string;
  onActivateOpen?(): void;
  onRecordingChange?(recording: boolean): void;
  save(value: string): void;
}) {
  const [draft, setDraft] = useState<string>();
  const shortcut = action.startsWith("shortcut:") ? action.slice(9) : "";
  const process = action.startsWith("activate:") ? action.slice(9) : "";
  const kind = draft ?? (shortcut ? "keyboardShortcut" : process ? "activate" : action);
  const commit = (value: string) => { setDraft(undefined); save(value); };
  return <>
    <label className="field-stack"><span>绑定操作</span>
      <select value={kind} onChange={({ target: { value } }) => {
        if (value === "keyboardShortcut" || value === "activate") {
          setDraft(value);
          if (value === "activate") onActivateOpen?.();
        } else {
          commit(value);
        }
      }}>
        {actionOptions.filter(([key]) => key === "none" ||
          axes.has(control) === (key === "mouseMove" || key === "mouseScroll"))
          .map(([key, label]) => <option key={key} value={key}>{label}</option>)}
      </select>
    </label>
    {kind === "keyboardShortcut" && (
      <ShortcutRecorder
        value={shortcut}
        onRecordingChange={onRecordingChange}
        onChange={(key) => commit(`shortcut:${key}`)}
      />
    )}
    {kind === "activate" && (
      <ProcessField
        initial={process}
        label="目标进程"
        submit="应用"
        listId={listId}
        onSubmit={(name) => commit(`activate:${name}`)}
      />
    )}
  </>;
}

export function MappingEditor({
  configuration,
  controls: liveControls,
  initialControl,
  onSave,
  onReset,
  saveStatus,
  undoResetApp,
  onUndoReset,
  onRefreshProcesses,
}: MappingEditorProps) {
  const [app, setApp] = useState("");
  const [adding, setAdding] = useState(false);
  const [selected, setSelected] = useState(initialControl ?? "");
  const recordingRef = useRef(false);
  const previousControlsRef = useRef<Record<string, number>>({});
  const itemRefs = useRef<Record<string, HTMLButtonElement | null>>({});

  useEffect(() => {
    if (initialControl) setSelected(initialControl);
  }, [initialControl]);

  const presentation = getControllerPresentation(configuration?.controllerType ?? "xbox");
  const { controls } = presentation;
  const controlKeys = useMemo(() => new Set(controls.map((item) => item.key)), [controls]);

  useEffect(() => {
    if (!liveControls) return;
    const previous = previousControlsRef.current;
    previousControlsRef.current = liveControls;
    if (recordingRef.current) return;

    for (const [rawKey, value] of Object.entries(liveControls)) {
      if (value <= 0.5 || (previous[rawKey] ?? 0) > 0.5) continue;
      const mappedKey = runtimeControlAliases[rawKey] ?? rawKey;
      if (axes.has(mappedKey) || !controlKeys.has(mappedKey)) continue;
      setSelected(mappedKey);
      itemRefs.current[mappedKey]?.scrollIntoView?.({ block: "nearest" });
      break;
    }
  }, [liveControls, controlKeys]);

  const current = controls.find(({ key }) => key === selected) ?? controls[0];
  const overrides = configuration?.overrides ?? {};
  const apps = new Set(Object.keys(overrides));
  if (app) apps.add(app);
  const diff = app && Object.hasOwn(overrides, app) ? overrides[app] : {};
  const mappings = { ...configuration?.mappings, ...diff };
  const status = saveStatus?.[`mapping:${app}`];
  const disabled = !configuration || status?.state === "applying";

  const processSuggestions = useMemo(() => {
    const names = new Set<string>(configuration?.runningProcesses ?? []);
    if (configuration?.activeApp) names.add(configuration.activeApp);
    for (const existing of Object.keys(overrides)) names.add(existing);
    return [...names].sort((a, b) => a.localeCompare(b));
  }, [configuration?.runningProcesses, configuration?.activeApp, overrides]);

  const duplicateBinding = useMemo(() => {
    const currentAction = mappings[current.key];
    if (!currentAction || (!currentAction.startsWith("shortcut:") && !currentAction.startsWith("activate:"))) {
      return null;
    }
    const match = controls.find(({ key }) => key !== current.key && mappings[key] === currentAction);
    return match?.label ?? null;
  }, [controls, current.key, mappings]);

  const groupedControls = useMemo(() =>
    groupOrder
      .map((group) => ({ group, items: controls.filter((item) => item.group === group) }))
      .filter((section) => section.items.length > 0),
  [controls]);

  return <main className="workspace-page mapping-page">
    <datalist id="running-processes-list">
      {processSuggestions.map((name) => <option key={name} value={name} />)}
    </datalist>

    <header className="page-heading">
      <div><h1>按键映射</h1><p>全局映射适用于所有窗口，应用仅需覆盖差异按键；按下手柄按键可直接定位。</p></div>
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
      {adding ? <ProcessField label="应用进程名" submit="选择" listId="running-processes-list" onSubmit={(name) => { setApp(name); setAdding(false); }} />
        : <div className="page-actions">
          <button className="quiet-button" disabled={!configuration} onClick={() => { onRefreshProcesses?.(); setAdding(true); }}>添加应用</button>
          {app && <span className="mapping-mode">{Object.keys(diff).length} 个按键已覆盖</span>}
        </div>}
      {adding ? <button className="quiet-button" onClick={() => setAdding(false)}>取消</button> : <AutoSaveFeedback status={status} />}
    </div>
    {!configuration && <p role="status">等待主机配置；映射编辑暂不可用。</p>}
    <fieldset className="editor-grid" disabled={!configuration}>
      <section className="mapping-list" aria-label={`${presentation.statusName}按键列表`}>
        {groupedControls.map(({ group, items }) => (
          <Fragment key={group}>
            <div className="mapping-group-label">{controlGroupLabels[group]}</div>
            {items.map(({ key, label, keycap }) => (
              <button
                key={key}
                ref={(element) => { itemRefs.current[key] = element; }}
                type="button"
                aria-label={label}
                data-selected={current.key === key}
                aria-pressed={current.key === key}
                onClick={() => setSelected(key)}
              >
                <span className="keycap">{keycap}</span>
                <span className="mapping-row-body">
                  <strong>{label}</strong>
                  <small title={mappingLabel(mappings[key])}>{mappingLabel(mappings[key])}</small>
                </span>
                {app && <span className="mapping-row-shortcut" data-overridden={Boolean(diff[key]) || undefined}>{diff[key] ? "已覆盖" : "继承"}</span>}
              </button>
            ))}
          </Fragment>
        ))}
      </section>
      <section className="inspector-card">
        <div className="inspector-title">
          <h2>{current.label}</h2>
          <button className="quiet-button reset-control" disabled={disabled || (!!app && !diff[current.key])}
            onClick={() => onReset(app, current.key)}>{app ? "恢复全局" : "重置此按键"}</button>
        </div>
        {app && <p className="mapping-mode">全局：{mappingLabel(configuration?.mappings[current.key])}</p>}
        <Binding
          key={`${app}:${current.key}:${mappings[current.key]}`}
          control={current.key}
          action={mappings[current.key] ?? "none"}
          listId="running-processes-list"
          onActivateOpen={onRefreshProcesses}
          onRecordingChange={(recording) => { recordingRef.current = recording; }}
          save={(action) => onSave(app, { [current.key]: action })}
        />
        {duplicateBinding && (
          <p className="duplicate-binding">
            <AlertTriangle size={14} aria-hidden="true" />
            重复绑定：{duplicateBinding} 也会触发该操作。
          </p>
        )}
      </section>
    </fieldset>
  </main>;
}
