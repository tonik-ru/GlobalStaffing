<!--
    BBA Link
    Developer: Kawsar Ahmed and Nejc Fleimisch Bezlaj
    Example of use:
        <Link href="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->
<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';

	export let icon: string = '';
	export let iconSize: string | number = 'sm';
	export let iconAlign: 'left' | 'right' | 'center' | '' = 'left'; // default is left
	export let iconClass: string = '';
	export let href: string = 'javascript:void(0)'; // TODO make 'href' required field
	export let target: string = '';
	export let text: string = '';
	export let kind: 'primary' | 'default' | 'white' | 'success' | 'warning' | 'danger' | 'muted' | 'muted-light' = 'primary';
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
	let modalComponent: any;
	const handleModal = () => {
		import('./../modals/Empty.svelte').then((component) => {
			modalComponent = component.default;
			modalOpen = true;
		});
	};

	let hasSlots = $$slots.default != undefined ? true : false;
</script>

<a
	class="bbLink link-{kind} {className} {!text && !hasSlots ? 'td-n' : ''} {icon ? 'd-flex ai-c' : ''}"
	{href}
	target={target ? target : undefined}
	on:click|stopPropagation={modal ? () => handleModal() : undefined}
	on:click|stopPropagation={onClick}
	{...$$restProps}
>
	{#if icon != '' && (iconAlign == 'left' || iconAlign == 'center')}
		<SvgIcon {icon} className={iconClass || undefined} size={iconSize} iconAlign={text != '' ? iconAlign : ''} />
		{#if text || hasSlots}
			{text}
			<slot />
		{/if}
	{:else if icon != '' && iconAlign == 'right'}
		{text}
		<slot />
		<SvgIcon {icon} className={iconClass || undefined} size={iconSize} {iconAlign} />
	{:else}
		{text}<slot />
	{/if}
</a>

{#if modalOpen}
	<svelte:component this={modalComponent} bind:open={modalOpen} title={modalTitle} text={modalText} data={modalData}>
		{@html modalContent}
	</svelte:component>
{/if}
