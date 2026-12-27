/**
 * Default expanded/collapsed preferences for the six advice sections.
 * These preferences are read once when the page is created. Changing a
 * checkbox only changes the next page opening, not the current section state.
 */
export const SECTION_OPTIONS = [
  { id: 'outfitsToComplete', title: '可套装幻影化' },
  { id: 'completeOutfits', title: '已完整拥有的套装' },
  { id: 'cabinetOutfits', title: '已经放入收藏柜' },
  { id: 'cabinetCandidates', title: '可放入收藏柜' },
  { id: 'reclaims', title: '可失物回购' },
  { id: 'identical', title: '外观相同' },
] as const;

export type SectionId = typeof SECTION_OPTIONS[number]['id'];
export type SectionDefaults = Record<SectionId, boolean>;

const STORAGE_KEY = 'ffxiv-dresser-analyze:default-expanded-sections:v1';

const COLLAPSED_BY_DEFAULT: SectionDefaults = {
  outfitsToComplete: false,
  completeOutfits: false,
  cabinetOutfits: false,
  cabinetCandidates: false,
  reclaims: false,
  identical: false,
};

/** Read preferences, using all-collapsed defaults for first-time visitors. */
export function loadDefaultExpanded(): SectionDefaults {
  const defaults = { ...COLLAPSED_BY_DEFAULT };

  if (typeof window === 'undefined') return defaults;

  try {
    const raw = window.localStorage.getItem(STORAGE_KEY);
    if (!raw) return defaults;

    const saved: unknown = JSON.parse(raw);
    if (typeof saved !== 'object' || saved === null || Array.isArray(saved)) {
      return defaults;
    }

    for (const option of SECTION_OPTIONS) {
      const value = (saved as Record<string, unknown>)[option.id];
      defaults[option.id] = value === true;
    }
  } catch {
    // Private browsing or browser storage restrictions should not break the UI.
  }

  return defaults;
}

/** Persist the defaults that should be applied on the next page opening. */
export function saveDefaultExpanded(value: SectionDefaults): void {
  if (typeof window === 'undefined') return;

  try {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify(value));
  } catch {
    // The page remains usable even when localStorage is unavailable.
  }
}
