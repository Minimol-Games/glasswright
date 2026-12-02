// Escrita determinística de JSON: objetos indentados, listas de primitivos numa linha só
// (polígonos ficam compactos e o diff continua legível). Ordem das chaves preservada.
import { mkdirSync, writeFileSync } from "node:fs";
import { dirname } from "node:path";

export function stringify(value, indent = "") {
  const next = indent + "  ";
  if (value === undefined) return "null";
  if (value === null || typeof value !== "object") return JSON.stringify(value);
  if (Array.isArray(value)) {
    if (value.length === 0) return "[]";
    if (value.every((x) => x === null || typeof x !== "object")) return "[" + value.map((x) => JSON.stringify(x)).join(",") + "]";
    if (value.every((x) => Array.isArray(x) && x.every((y) => y === null || typeof y !== "object")))
      return "[\n" + value.map((x) => next + stringify(x, next)).join(",\n") + "\n" + indent + "]";
    return "[\n" + value.map((x) => next + stringify(x, next)).join(",\n") + "\n" + indent + "]";
  }
  const keys = Object.keys(value).filter((k) => value[k] !== undefined); // como JSON.stringify: undefined some
  if (keys.length === 0) return "{}";
  return "{\n" + keys.map((k) => next + JSON.stringify(k) + ": " + stringify(value[k], next)).join(",\n") + "\n" + indent + "}";
}

export function writeJson(path, data) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, stringify(data) + "\n", "utf8");
}
