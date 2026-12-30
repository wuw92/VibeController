import { useEffect, useMemo, useRef, useState } from "react";
import { appBridge } from "./AppBridge";
import type { AutoSaveStatus, CommandType, RuntimeConfiguration } from "./types";
import type { SettingsValues } from "../pages/Settings";

type Mappings = Record<string, string>;
type Change = { apply?: (configuration: RuntimeConfiguration) => RuntimeConfiguration; acceptedRevision?: number };

export function useConfigurationChanges(confirmed?: RuntimeConfiguration) {
  const [changes, setChanges] = useState<Record<string, Change>>({});
  const [errors, setErrors] = useState<Record<string, string | undefined>>({});
  const latest = useRef<Record<string, Change>>({});
  const [undoResetApp, setUndoResetApp] = useState<string>();
  const mappingRevision = useRef(0);
  const [persistenceError, setPersistenceError] = useState<string | null>(null);
  useEffect(() => appBridge.subscribe((message) => {
    if (message.type === "settingsPersistence") setPersistenceError(message.payload.error);
  }), []);

  const active = Object.entries(changes).filter(([, change]) => change.acceptedRevision === undefined ||
    (confirmed?.revision ?? 0) < change.acceptedRevision);
  const configuration = useMemo(() => confirmed && Object.values(changes).reduce((current, change) =>
    change.apply && (change.acceptedRevision === undefined || (confirmed.revision ?? 0) < change.acceptedRevision)
      ? change.apply(current) : current, confirmed), [confirmed, changes]);
  const statuses: Record<string, AutoSaveStatus> = Object.fromEntries(Array.from(new Set([...Object.keys(changes), ...Object.keys(errors)])).map((context) =>
    [context, errors[context] ? { state: "error", error: errors[context] } :
      active.some(([key]) => key === context) ? { state: "applying" } : { state: "idle" }]));

  const submit = async (context: string, type: CommandType, payload: unknown, apply?: Change["apply"]) => {
    const change: Change = { apply };
    latest.current[context] = change;
    setChanges((current) => ({ ...current, [context]: change }));
    setErrors((current) => ({ ...current, [context]: undefined }));
    try {
      const result = await appBridge.request(type, payload);
      if (latest.current[context] === change) {
        if (result.succeeded)
          setChanges((current) => ({ ...current, [context]: { ...change, acceptedRevision: result.configuration.revision ?? 0 } }));
        else {
          setChanges((current) => { const next = { ...current }; delete next[context]; return next; });
          setErrors((current) => ({ ...current, [context]: result.error ?? "更改未完成" }));
        }
      }
      return result.succeeded;
    } catch (error) {
      if (latest.current[context] === change) {
        setChanges((current) => { const next = { ...current }; delete next[context]; return next; });
        setErrors((current) => ({ ...current, [context]: String(error) }));
      }
      return false;
    }
  };

  const changeMapping = (app: string, changes: Mappings) => {
    mappingRevision.current++;
    setUndoResetApp(undefined);
    const mappings = { ...(app ? configuration?.overrides?.[app] : configuration?.mappings), ...changes };
    void submit(`mapping:${app}`, "updateMapping", { app, mappings: changes }, (current) => app
      ? { ...current, overrides: { ...current.overrides, [app]: mappings } }
      : { ...current, mappings });
  };
  const changeSettings = (settings: SettingsValues) => {
    void submit("settings", "updateSettings", settings, (current) => ({ ...current, ...settings }));
  };
  const resetMapping = async (app: string, control?: string) => {
    const revision = ++mappingRevision.current;
    const succeeded = await submit(`mapping:${app}`, "resetDefaults", { app, ...(control ? { control } : {}) });
    if (succeeded && revision === mappingRevision.current) setUndoResetApp(app);
  };
  const undoReset = () => {
    if (undoResetApp === undefined) return;
    mappingRevision.current++;
    void submit(`mapping:${undoResetApp}`, "resetDefaults", { app: undoResetApp, undo: true });
    setUndoResetApp(undefined);
  };
  return { configuration, statuses, persistenceError, changeMapping, changeSettings, resetMapping, undoResetApp, undoReset };
}
