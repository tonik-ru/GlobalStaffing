<!--
    BBA InView
    Developer: Kawsar Ahmed
    Example of use:

    let isInView = false;

    <InView bind:isInView>
        <Progress
            className="trans_p_prog"
            animated={isInView}
            progress={45} />
    </InView>    
-->
<script>
	import { onMount } from 'svelte';

	export let root = undefined,
		isInView = false;
	let observer, element;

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
