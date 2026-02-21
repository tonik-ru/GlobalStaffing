Applies to: **/services.ts

## Store Update Rules
- Do NOT create custom wrapper functions like `FeatureStoreUpdate` for each store. Use the existing `storeUpdate(StoreName, state)` utility directly.
- To reset a store to defaults, use `storeUpdate(StoreName, new StateClass(), { replace: true })` instead of manually setting each property back to default values.
- When opening modals/panels, only set the properties that need to change from defaults.
- When closing modals/panels, reset to defaults with `new StateClass()` and `{ replace: true }`.

```typescript
// Example: src/lib/components/Feature/services.ts
import { eAppLockType, eGetNFTStatsType, eResponseType } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch from '$services/utilities/fetch';
import { storeUpdate, purgeCacheByEndpoint } from '$services/utilities/stores';

// State class for business logic (business means anything not directly affecting the UI but logic that computes, fetches to APIs etc)
export class FeatureState {
    items: Item[] = [];
    selectedItem: Item | undefined = undefined;
}
// Store
export const FeatureStore = writable(new FeatureState());

// State class for UI logic - anything to do with UI like showing modal, toggles, buttons etc
export class FeatureUIState {
    loading: boolean = false;
    toggleChartType: eChartType = eChartType.fiat;
}
// Store
export const FeatureUIStore = writable(new FeatureUIState());

// Static Data class - non computed static data for example like grid headers etc
export class FeatureData {
	breakdownHeaders: iDataGridDynamicHeader[] = [
		{ text: 'Name', id: 'name', sortable: true },
		{ text: 'Revenue', id: 'totalGross', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Cost', id: 'totalCost', dataType: 'currency', sortable: true, align: 'end' },
		{ text: 'Net', id: 'totalNet', dataType: 'currency', sortable: true, align: 'end', customCellID: 'net' },
		{ text: 'Margin', id: 'marginPct', dataType: 'number', sortable: true, align: 'end', suffix: '%', customCellID: 'margin' },
		{ text: 'kWh', id: 'totalKwh', dataType: 'numberFormatted', sortable: true, align: 'end' },
		{ text: 'Avg Hashrate', id: 'avgHashrate', dataType: 'numberFormatted', sortable: true, align: 'end', customCellID: 'hashrate' }
	];
}

// Service class
export class FeatureService {
    getState() {
        return get(FeatureStore);
    }

    async loadItems() {
        await storeUpdate(FeatureUIStore, { loading: true });
        const response = await fetch.POSTJSONSILENT('getItems', {});
        if (response.ok) {
            const data = await response.json();
            await storeUpdate(FeatureStore, { items: data.items });
        }
        await storeUpdate(FeatureUIStore, { loading: false });
    }

    // Example: reset store to defaults
    async closeModal() {
        await storeUpdate(FeatureUIStore, new FeatureUIState(), { replace: true });
    }
}
```
