<!--
    BBA InView
    Developer: Kawsar Ahmed
    Example of use:

    <InView let:isInView>
        <Progress
            className="trans_p_prog"
            animated={isInView}
            progress={45} />
    </InView>    
-->
<script>
	import { onMount } from 'svelte';

	let observer,
		element,
		isInView = false;

	$: isInView = isInView;

	const onChangeVisibility = (e) => {
		isInView = e[0].isIntersecting;
	};

	onMount(() => {
		observer = new IntersectionObserver(onChangeVisibility);
		observer.observe(element);

		return () => {
			if (observer) {
				observer.disconnect();
				observer = null;
			}
		};
	});
</script>

<div class="bbaInView" bind:this={element}>
	<slot {isInView} />
</div>
