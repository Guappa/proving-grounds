import type {} from "altspacevr-kit/sdk";
import { startPage } from "./startPage.ts";

window.addEventListener("bs-loaded", () => startPage(BS.Scene.GetInstance()));
