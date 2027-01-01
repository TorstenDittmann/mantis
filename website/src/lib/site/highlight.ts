import hljs from "highlight.js/lib/core";
import bash from "highlight.js/lib/languages/bash";
import csharp from "highlight.js/lib/languages/csharp";
import ini from "highlight.js/lib/languages/ini";
import json from "highlight.js/lib/languages/json";

hljs.registerLanguage("bash", bash);
hljs.registerLanguage("csharp", csharp);
hljs.registerLanguage("ini", ini);
hljs.registerLanguage("json", json);

const names: Record<string, string> = { sh: "bash", toml: "ini", cs: "csharp" };
const plain = (text: string) =>
  text.replace(/&/g, "&amp;").replace(/</g, "&lt;");

/** Returns the code as HTML. An unknown language comes back escaped and uncoloured. */
export const highlight = (text: string, lang = "") => {
  const language = names[lang] ?? lang;
  return hljs.getLanguage(language)
    ? hljs.highlight(text, { language }).value
    : plain(text);
};
