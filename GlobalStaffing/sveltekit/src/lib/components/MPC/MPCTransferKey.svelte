<script lang="ts">
	import { onMount } from 'svelte';
	import { MPCKeyTransferStore } from './services';
	import SlideWrapper from '$elements/MobileSlidePages/SlideWrapper.svelte';
	import Slide from '$elements/MobileSlidePages/Slide.svelte';

	let mobileStep = 0;
	let numSlides = 2;
</script>

{#if $MPCKeyTransferStore.open}
	<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="mpcKeyTransferSlideWrapper">
		<Slide index={0} slideWidthPercent={100 / numSlides}>asd</Slide>
		<Slide index={1} slideWidthPercent={100 / numSlides}>23232</Slide>
	</SlideWrapper>
{/if}
