<script lang="ts">
    import { getContext } from 'svelte';
    import { createEventDispatcher } from 'svelte';

    export let text: any = '';
    export let onClick: any = undefined;
    export let kind: any = 'button'; // button, pill
    export let size: string = '';
    export let className: string = '';
    export let checked = false;
    export let required = false;

    const dispatch = createEventDispatcher();

    let group = getContext('ToggleGroup');
</script>

<div
    class="bbToggle {kind} {kind == 'button'
        ? checked
            ? 'btn btn-primary'
            : 'btn btn-default s__3'
        : ''} {kind == 'pill'
        ? checked
            ? 'btn btn-primary round'
            : 'btn btn-default round'
        : ''} {className} {size != '' ? 'btn-' + size : ''}"
    class:active={checked}
    on:click|preventDefault={onClick}
    aria-required={required || undefined}
    aria-checked={(required && checked) || undefined}
    {...$$restProps}>
    <slot />{text}
</div>
