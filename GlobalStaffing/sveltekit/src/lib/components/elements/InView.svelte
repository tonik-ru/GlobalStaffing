<!--
    BBA InView
    Developer: 
    Example of use:

    <InView let:isInView>
        <Progress
            className="trans_p_prog"
            animated={isInView}
            progress={45} />
    </InView>    
-->
<script lang="ts">
	import { onMount } from 'svelte';
	import { createEventDispatcher } from 'svelte';
	import { ActivityLoader } from '$lib/services/loaders';

	export let promise: (() => Promise<any>) | undefined = undefined;
	export let promiseLoader = true;
	export let keepAliveOnOutView = false;
	export let observerRootMargin: string = '100px 0px 100px 0px'; // 100px before and after element
	export let disabled: boolean = false;

	let observer: IntersectionObserver | null,
		element: any,
		isInView = false;

	$: promiseFinished = false;

	const dispatch = createEventDispatcher();

	$: isInView = isInView;

	const onChangeVisibility = async (e: any) => {
		isInView = e[0].isIntersecting;
		if (isInView) {
			if (keepAliveOnOutView) {
				if (observer) {
					observer.disconnect();
					observer = null;
				}
			}
			if (promise && !promiseFinished) {
				await promise().then(async () => {
					if (!promiseFinished) {
						setTimeout(() => {
							promiseFinished = true;
						}, 50);
					}
					dispatch('inView');
				});
				return;
			}
			dispatch('inView');
		} else {
			dispatch('outView');
		}
	};

	onMount(() => {
		if (disabled) return;
		observer = new IntersectionObserver(onChangeVisibility, { rootMargin: observerRootMargin, threshold: 0 });
		observer.observe(element);

		return () => {
			if (observer) {
				observer.disconnect();
				observer = null;
			}
		};
	});
</script>

<div class="bbaInView" bind:this={element} {...$$restProps}>
	{#if disabled}
		<slot {isInView} />
	{:else if promise}
		{#if promiseFinished}
			<slot {isInView} />
		{:else if promiseLoader && !promiseFinished}
			<ActivityLoader />
		{/if}
	{:else}
		<slot {isInView} />
	{/if}
</div>
