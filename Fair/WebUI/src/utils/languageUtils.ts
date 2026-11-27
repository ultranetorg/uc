const normalize = (language: string): string => language.toLowerCase().replace("_", "-")

const primaryLanguage = (language: string): string => normalize(language).split("-")[0]

export const pickByBrowserLanguage = <T extends { language: string }>(
  items: readonly T[],
  language: string = navigator.language ?? "",
): T | undefined =>
  items.find(x => normalize(x.language) === normalize(language)) ??
  items.find(x => primaryLanguage(x.language) === primaryLanguage(language)) ??
  items.find(x => primaryLanguage(x.language) === "en") ??
  items[0]
