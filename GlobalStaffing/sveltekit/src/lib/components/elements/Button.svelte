<script lang="ts">
	import fetch from '$lib/services/utilities/fetch';
	import SvgIcon from '$elements/SvgIcon.svelte';
	import { createEventDispatcher, onMount } from 'svelte';

	export let text: string = '',
		id: string = '',
		textAlign: 'center' | 'left' | 'right' = 'center', // left, center
		sub: string = '',
		disabled: boolean = false,
		onClick: VoidFunction | any = undefined,
		postURL: string = '', // API URL where to submit serialized string after validating included form elements // checks automatically
		postForm: string = '', // Either class name or ID to identify parent element of form elements // parses and validates automatically // if empty, logic will try to get it automatically for general cases
		postData: any = undefined,
		postJSON: string = '',
		response: any = undefined,
		kind: string | 'primary' | 'default' | 'success' | 'danger' | 'warning' | 'info' | 'light' | 'dark' | 'link' | 'default wire' | 'blur' = 'primary',
		size: string | number = '',
		className: string = '',
		successMessage: string = '',
		icon: string = '',
		iconAlign: 'left' | 'right' | 'center' = 'left',
		iconSize: string | number = 14,
		iconSizeH: number | undefined = undefined,
		iconOnly: boolean | undefined = undefined,
		iconClass: string = '',
		coinCode: string = '',
		tip: string = '',
		showCoinCode = false,
		clipboard: string = '',
		loading: boolean = false,
		loadingShowOnClick = false,
		loadingMinimumShowTime = 0,
		validate: string = ''; // pass id or class of parent that wraps fields to validate before save !! OR element object

	let valid: boolean | undefined = true, // default set to valid unless validate function returns false
		postFunction: (event: UI.mouseEventH) => void,
		validateFunction: (parent: string | Element) => boolean | undefined,
		modalComponent: any,
		modalOpen = false,
		modalProps: any = {},
		responseData: any = [],
		responseOK = false;

	let ref;
	const dispatch = createEventDispatcher();

	onMount(async () => {
		await handleValidateInit();
	});

	const handleValidateInit = async () => {
		// if icon_only is true then no margin issue. also default icon_align is left
		//$: icon_align = icon_only ? '' : icon_align == '' ? 'left' : icon_align;
		// VALIDATE
		if (validate) {
			import('$lib/services/utilities/validate').then(async (validator) => {
				validateFunction = validator.Validate;
			});
		}

		if (postURL != '' && postForm != '') {
			postFunction = (event: UI.mouseEventH) => {
				let target = event.target as Element;
				let parentForm: Element | null | undefined = undefined;
				if (postForm == '') {
					if (target && target?.closest('.OverlayBox')) parentForm = document.querySelector('.OverlayBox');
					else parentForm = target != undefined ? (target.parentNode?.parentNode as Element) : undefined;
				} else {
					parentForm = postForm.startsWith('#') ? document.querySelector(postForm) : document.querySelector('#' + postForm);
					if (parentForm == undefined) parentForm = postForm.startsWith('.') ? document.querySelector(postForm) : document.querySelector('.' + postForm);
				}
				if (parentForm != undefined) {
					import('$lib/services/utilities/serialize').then((res) => {
						let ser = res.Serialize(parentForm);
						if (!ser) {
							parentForm?.scrollIntoView({ behavior: 'smooth' });
						} else {
							let resp: any;
							if (successMessage == '') {
								fetch.POST(postURL, ser).then((res) => {
									resp = res;
									if (resp.ok) {
										dispatch('submit');
									} else {
										alert('Problem submitting from Button component');
									}
								});
								dispatch('submit');
							} else {
								fetch.POST(postURL, ser).then((res) => {
									resp = res;
									import('./Modal.svelte').then((res) => {
										if (resp.ok) {
											modalOpen = true;
											modalProps['title'] = 'Success';
											modalProps['text'] = successMessage;
											modalProps['kind'] = 'success';
											modalComponent = res.default;
											responseOK = true;
										}
									});
								});
							}
						}
					});
				}
			};
		} else if (postURL != '' && postData != undefined) {
			postFunction = async () => {
				if (validateFunction) {
					valid = await validateFunction(validate);
					if (!valid) return;
				}

				let processData;
				if (typeof postData == 'string') {
					// Expected serialized string, example: ?id=1&value=100 // ? at the beginning is optional and will be added automatically if missing
					processData = postData.startsWith('?') ? postData : '?' + postData;
				} else {
					processData = postData;
				}

				let resp;
				let a = typeof processData == 'object' ? postURL : postURL + processData;
				let b = typeof processData == 'object' ? processData : {};
				fetch.POST(a, b).then((res) => {
					resp = res;
					if (resp.ok) {
						dispatch('submit');
					} else {
						alert('Problem submitting');
					}
				});
			};
		} else if (postURL != '' && postJSON != undefined) {
			postFunction = async () => {
				if (validateFunction) {
					valid = await validateFunction(validate);
					if (!valid) return;
				}

				const save = await fetch.SAVEJSON(postURL, postJSON);

				let resp = await save;
				let respBody = await save.json();

				if (resp.ok) {
					if (successMessage) {
						import('../modals/Success.svelte').then((res) => {
							modalProps['text'] = successMessage;
							modalComponent = res.default;
							modalOpen = true;
						});
					}
					responseOK = true;
					if (!modalOpen) {
						response = respBody;
						dispatch('submit', { detail: response });
					}
				} else {
					import('../modals/Error.svelte').then((res) => {
						responseData = respBody;
						modalComponent = res.default;
						modalOpen = true;
					});
					responseOK = false;
				}
			};
		} else if (validate) {
			postFunction = async () => {
				if (validateFunction) {
					valid = await validateFunction(validate);
					if (!valid) return;
				}
				if (valid) {
					dispatch('submit');
				}
			};
		}
	};

	const handleValidateOnClick = async (event) => {
		if (onClick && validateFunction) {
			loading = true;
			valid = await validateFunction(validate);
			if (valid && typeof onClick == 'function') {
				await onClickHandler(event);
			}
			setTimeout(() => {
				loading = false;
			}, loadingMinimumShowTime);
		}
	};

	let hcTmr: NodeJS.Timeout;
	let hcTmr2: NodeJS.Timeout;
	let originalIcon = icon;
	const handleClipboard = async () => {
		navigator.clipboard.writeText(clipboard).then(function () {
			icon = 'nopack/animated-fixed-loader';
			clearTimeout(hcTmr);
			hcTmr = setTimeout(function () {
				icon = 'check-black';
				clearTimeout(hcTmr2);
				hcTmr2 = setTimeout(() => {
					icon = originalIcon;
					clearTimeout(hcTmr);
				}, 2000);
			}, 950);
		});
	};

	const onClickHandler = async (event) => {
		if (onClick) {
			const rW = ref?.style.width;
			if (ref) {
				ref.style.minWidth = ref.offsetWidth + 'px';
			}
			loading = true;
			Promise.resolve(onClick(event)).then(() => {
				if (ref && ref.style && rW) {
					ref.style.minWidth = rW;
				}
				setTimeout(() => {
					loading = false;
				}, loadingMinimumShowTime);
			});
		}
	};
</script>

<button
	id={id || 'bbBtn-' + Math.random().toString(36).substring(2, 15)}
	bind:this={ref}
	class="btn relative btn-{kind}{typeof size === 'string' && size != '' ? ' btn-' + size : ''}{className != '' ? ' ' + className : ''}{text == '' ? ' iconOnly' : ''} {textAlign != 'center'
		? 'justify-between'
		: ''}"
	class:disabled={loading || disabled}
	class:loading
	data-tip={tip || undefined}
	on:click|preventDefault={!validate ? onClickHandler : handleValidateOnClick}
	on:click|preventDefault={postFunction}
	on:click|preventDefault={clipboard != '' ? () => handleClipboard() : undefined}
	style="{typeof size === 'number' && size ? 'height:' + size + 'px;min-height:' + size + 'px;max-height:' + size + 'px;' : ''} {$$restProps.style ?? ''}"
>
	{#if loading}
		<span class="btnloadspinner absolute flex items-center justify-center">
			<SvgIcon icon="nopack/animated-fixed-loader" size={18} />
		</span>
	{/if}
	{#if (icon != '' || coinCode != '') && (iconAlign == 'left' || iconAlign === 'center' || iconOnly != undefined)}
		<SvgIcon
			{icon}
			size={iconSize}
			sizeH={iconSizeH || undefined}
			{coinCode}
			{showCoinCode}
			{iconAlign}
			className="{iconSize != 'sm' ? '' : 'button-' + size}{text == '' ? ' iconOnly' : ''} {iconClass}"
		/>
	{/if}
	{#if icon == '' || ((icon != '' || coinCode != '') && iconOnly == undefined)}
		<span class="flex flex-col {textAlign == 'center' ? 'items-center justify-center' : 'items-start justify-start'} lh-1">
			{text}
			{#if sub}
				<span class="fs80 lh-1">{sub}</span>
			{/if}
		</span>
	{/if}
	{#if (icon != '' || coinCode != '') && iconAlign == 'right'}
		<SvgIcon
			{icon}
			size={iconSize}
			sizeH={iconSizeH || undefined}
			{coinCode}
			{showCoinCode}
			{iconAlign}
			className="{iconSize != 'sm' ? '' : 'button-' + size}{text == '' ? ' iconOnly' : ''} {iconClass}"
		/>
	{/if}
	<slot />
</button>

<!-- OverlayBox for post response message popups-->
{#if modalOpen}
	<svelte:component this={modalComponent} bind:open={modalOpen} data={responseData} {...modalProps} on:close={() => (responseOK ? dispatch('submit') : undefined)} />
{/if}

<style>
	:global(.btn.loading > *:not(.btnloadspinner)) {
		opacity: 0 !important;
	}
</style>
