<!--
    BBA Link
    Developer: Kawsar Ahmed and Nejc Fleimisch Bezlaj
    Example of use:
        <Link href="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->
<script lang="ts">
    import { SvgIcon } from '../../services/elements';

    export let icon: string = '';
    export let iconSize: string | number = 'sm';
    export let iconAlign: string = 'left'; // default is left
    export let href: string = 'javascript:void(0)'; // TODO make 'href' required field
    export let target: string = '';
    export let text: string = '';
    export let kind: string = 'primary';
    export let onClick: any = [];
    export let modal: boolean = false;
    export let modalContent: string = '';
    export let modalTitle: string = '';
    export let modalText: string = '';
    export let modalData: Array<object> = [];
    export let className: string = '';

    if (modal) {
        href = 'javascript:void(0)';
        target = '';
    }

    let modalOpen = false;
    let modalComponent;
    const handleModal = () => {
        import('./../modals/Empty.svelte').then((component) => {
            modalComponent = component.default;
            modalOpen = true;
        });
    };

    let hasSlots = $$slots.default != undefined ? true : false;
</script>

<a
    class="bbLink link-{kind} {className} {!text && !hasSlots ? 'td-n' : ''}"
    {href}
    target={target ? target : undefined}
    on:click|stopPropagation={modal ? () => handleModal() : undefined}
    on:click|stopPropagation={onClick}
    {...$$restProps}>
    {#if icon != '' && (iconAlign == 'left' || iconAlign == 'center')}
        <SvgIcon {icon} size={iconSize} {iconAlign} />
        {#if text || hasSlots}
            {text}
            <slot />
        {/if}
    {:else if icon != '' && iconAlign == 'right'}
        {text}
        <slot />
        <SvgIcon {icon} size={iconSize} {iconAlign} />
    {:else}
        {text}<slot />
    {/if}
</a>

{#if modalOpen}
    <svelte:component
        this={modalComponent}
        bind:open={modalOpen}
        title={modalTitle}
        text={modalText}
        data={modalData}>
        {@html modalContent}
    </svelte:component>
{/if}
