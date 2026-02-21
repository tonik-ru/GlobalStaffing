When to use: Rules for using the Input component - read when adding or modifying Input fields

## Input Component Usage

### Binding numeric values
For Input components with `type="number"` or currency/formatted values, bind to `valueUnmasked` instead of `value`. This ensures formatting is stripped and you get the raw numeric value.

```svelte
<!-- Correct: use valueUnmasked for numbers -->
<Input
    label="Cost"
    type="number"
    bind:valueUnmasked={$Store.cost}
    suffix="Â˘/kW"
/>

<!-- Incorrect: value may contain formatted string -->
<Input
    label="Cost"
    type="number"
    bind:value={$Store.cost}
    suffix="Â˘/kW"
/>
```

### When to use value vs valueUnmasked
- `bind:value` - Use for text, email, password, and other non-numeric inputs
- `bind:valueUnmasked` - Use for number, currency, percentage, and any formatted numeric inputs

### Address Autocomplete Pattern

When implementing address forms with Google Places autocomplete, follow this pattern:

1. **Import utilities:**
```svelte
import { getCountries, getStates } from '$lib/services/misc/getCountriesStates';
```

2. **Declare variables:**
```svelte
let countries: any;
let states: any;
```

3. **Load countries when modal/form opens:**
```svelte
$: if ($Store.modalOpen && !countries) {
    (async () => {
        countries = await getCountries();
        if ($Store.country) {
            await getState($Store.country);
        }
    })();
}
```

4. **Create getState function:**
```svelte
const getState = async (country: string) => {
    states = await getStates(country);
};
```

5. **Country Dropdown configuration:**
```svelte
<Dropdown
    id="form_country"
    allowInitialRun
    search
    flags
    addressAutocomplete={{
        addressInputID: 'form_address1',
        postcodeInputID: 'form_zip',
        stateSelectID: 'form_state',
        cityInputID: 'form_city'
    }}
    label="Country"
    bind:selectedValue={$Store.country}
    placeholder="Choose a country"
    items={countries}
    on:select={() => {
        getState($Store.country);
    }}
    itemsConstructor="text:name,value:code"
/>
```

6. **Address Input fields with matching IDs:**
```svelte
<Input
    id="form_address1"
    label="Address 1"
    bind:value={$Store.address1}
    placeholder="Enter address"
/>

<Input
    id="form_city"
    label="City"
    bind:value={$Store.city}
    placeholder="Enter city"
/>

<Input
    id="form_zip"
    label="Zip"
    bind:value={$Store.zip}
    placeholder="Enter zip code"
/>
```

7. **State Dropdown configuration:**
```svelte
{#if states}
    <Dropdown
        id="form_state"
        search
        allowProgrammaticUpdate
        label="State"
        items={states}
        bind:selectedValue={$Store.state}
        placeholder="Choose a state"
        itemsConstructor="text:Value,value:ID"
    />
{:else}
    <Input
        label="State"
        bind:value={$Store.state}
        placeholder="Enter state"
    />
{/if}
```

**Key points:**
- Country dropdown must have `addressAutocomplete` prop with object mapping IDs for address1, zip, state, city
- All address-related inputs must have matching `id` attributes
- State dropdown uses `allowProgrammaticUpdate` to allow Google Places to update it
- State dropdown uses `itemsConstructor="text:Value,value:ID"` (capital V and I)
- Country dropdown uses `itemsConstructor="text:name,value:code"` (lowercase)
- Load countries when modal opens, load states when country is selected
