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

	export let root = undefined;
	let observer,
		element,
		isInView = false;

	$: isInView = isInView;

	const onChangeVisibility = (e) => {
		isInView = e[0].isIntersecting;
	};

	onMount(() => {
		let options = {
			root: root,
		};

		observer = new IntersectionObserver(onChangeVisibility, options);
		observer.observe(element);
	});
</script>

<div class="bbaInView" bind:this={element}>
	<slot {isInView} />
</div>
