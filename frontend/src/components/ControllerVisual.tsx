import type { ControllerType } from "../app/types";
import { PlayStationController } from "./PlayStationController";
import { TclRemoteController } from "./TclRemoteController";
import { XboxController } from "./XboxController";

interface ControllerVisualProps {
  controllerType: ControllerType;
  controls: Record<string, number>;
  onSelectControl?(control: string): void;
}

export function ControllerVisual({ controllerType, controls, onSelectControl }: ControllerVisualProps) {
  if (controllerType === "playStation5") {
    return <PlayStationController controls={controls} onSelectControl={onSelectControl} />;
  }
  if (controllerType === "tclRc901a") {
    return <TclRemoteController controls={controls} onSelectControl={onSelectControl} />;
  }
  return <XboxController controls={controls} onSelectControl={onSelectControl} />;
}
