When to use: Button component usage - read when adding, modifying, or styling Button elements, onClick handlers, button icons, or button loading states

# Button Component Usage

## Available Props

| Prop | Type | Default | Description |
|------|------|---------|-------------|
| `text` | string | '' | Button label text |
| `icon` | string | '' | Icon name from sprite |
| `iconAlign` | 'left' \| 'right' \| 'center' | 'left' | Icon position |
| `iconClass` | string | '' | Additional classes for icon (e.g., 'text-success', 'text-danger') |
| `iconSize` | string \| number | 14 | Icon size |
| `iconOnly` | boolean | undefined | Show only icon, no text |
| `kind` | string | 'primary' | Button style: primary, default, success, danger, warning, info, light, dark, link, white, blur |
| `size` | string \| number | '' | Size: 'sm', 'lg', or pixel number |
| `disabled` | boolean | false | Disable button |
| `loading` | boolean | false | Show loading spinner |
| `onClick` | function | undefined | Click handler (async supported) |
| `tip` | string | '' | Tooltip text |
| `clipboard` | string | '' | Text to copy on click |
| `validate` | string | '' | Parent selector to validate before action |

## Use icon prop instead of slot for icons

When adding icons to buttons, use the `icon` and `iconClass` props instead of putting SvgIcon in a slot.

```svelte
// BAD - wasteful, unnecessary import
<Button kind="white" onClick={handleClick}>
  <SvgIcon icon="check-black" className="text-success" size={12} />
  <span>Save</span>
</Button>

// GOOD - use built-in props
<Button
  text="Save"
  kind="white"
  icon="check-black"
  iconClass="text-success"
  onClick={handleClick}
/>
```

## Dynamic icons based on state

For conditional icons, use ternary in the icon prop:

```svelte
<Button
  text="Test Connection"
  icon={testResult === 'success' ? 'check-black' : testResult === 'failed' ? 'close' : ''}
  iconClass={testResult === 'success' ? 'text-success' : 'text-danger'}
  onClick={runTest}
/>
```

## onClick handles async automatically

The Button component wraps onClick in Promise.resolve(), so async functions work and show loading state automatically.

```svelte
<Button text="Save" onClick={async () => await saveData()} />
```
