import { createSignal } from 'solid-js';
import { useStore } from './useStore';
import {
  loadDefaultExpanded,
  saveDefaultExpanded,
  SECTION_OPTIONS,
  type SectionDefaults,
  type SectionId,
} from '../sectionPreferences';

export function Refresh() {
  const store = useStore();
  const [ auto, setAuto ] = createSignal(true);
  const [ defaultExpanded, setDefaultExpanded ] = createSignal<SectionDefaults>(loadDefaultExpanded());
  const offAuto = () => setAuto(false);

  const updateDefaultExpanded = (id: SectionId, checked: boolean) => {
    const next = { ...defaultExpanded(), [id]: checked };
    setDefaultExpanded(next);
    saveDefaultExpanded(next);
  };

  window.setInterval(() => {
    if (auto()) {
      store.fetchDresser().catch(offAuto);
    }
  }, 2000);

  return (
    <div class="refresh">
      <label class="refresh--auto">
        <input type="checkbox" checked={auto()} onChange={e => setAuto(e.target.checked)} />
        自动刷新数据
      </label>
      <div class="refresh--defaults">
        <div class="refresh--defaults-title">每次打开网页默认展开：</div>
        {SECTION_OPTIONS.map(option => (
          <label class="refresh--section-option">
            <input
              type="checkbox"
              checked={defaultExpanded()[option.id]}
              onChange={e => updateDefaultExpanded(option.id, e.target.checked)}
            />
            {option.title}
          </label>
        ))}
      </div>
    </div>
  );
}
