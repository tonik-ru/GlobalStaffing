When to use: Mobile swipeable slider/wizard UI patterns - read when implementing mobile layouts with steps, wizards, swipe panels, or multi-screen flows

# Mobile Slider Wizard Pattern

Use this pattern when building desktop/mobile UIs that split content into swipeable slides on mobile while showing everything on desktop.

## Core Components

```typescript
import SlideWrapper from '$elements/MobileSlidePages/SlideWrapper.svelte';
import Slide from '$elements/MobileSlidePages/Slide.svelte';
import { route } from '$services/utilities/stores';
import { device } from '$lib/services/utilities/general';
import { navigationInterface } from '$components/Header/services';
import CanvasBlobBackground from '$components/loaders/CanvasBlobBackground.svelte';
import { fade } from 'svelte/transition';
```

## Mobile Detection

```typescript
$: _UIMobile = ($device.width <= 992 && $navigationInterface.navigationFull) || ($device.width <= 992 && !$navigationInterface.navigationFull) ? true : false;
```

## Step Tracking & Header Navigation

```typescript
let mobileStep = 0;
const numSlides = 2; // adjust based on number of slides

// Update header title and back button based on current step
// IMPORTANT: Always guard mobileUI access as it may be undefined during HMR
$: if (mobileStep === 1) {
    $route.data.title = 'Step 2 Title';
    if ($route.data.mobileUI) {
        $route.data.mobileUI.headerBackButton = () => {
            mobileStep = 0;
        };
    }
} else if (mobileStep === 2) {
    $route.data.title = 'Step 3 Title';
    if ($route.data.mobileUI) {
        $route.data.mobileUI.headerBackButton = () => {
            mobileStep = 1;
        };
    }
} else {
    $route.data.title = undefined;
    if ($route.data.mobileUI) $route.data.mobileUI.headerBackButton = undefined;
}

// Clean up on destroy
onDestroy(() => {
    mobileStep = 0;
    $route.data.title = undefined;
    if ($route.data.mobileUI) $route.data.mobileUI.headerBackButton = undefined;
});
```

## Template Structure

```svelte
<div id="wrapSlot" class="w-full! {_UIMobile ? 'h-full!' : 'flex flex-col items-start gap-0 md:flex-row '}">
	<div id="wrapContainer" class="flex flex-col {_UIMobile ? 'full-content-height p-0' : 'p-4'}">
		{#if $device.desktop}
			<!-- ====== DESKTOP VIEW ====== -->
			<div class="flex w-full! flex-col gap-6">
				<!-- All desktop content in single view -->
			</div>
		{:else}
			<!-- ====== MOBILE VIEW (SLIDER) ====== -->
			<SlideWrapper bind:activeSlide={mobileStep} {numSlides} validate className="uiSlideWrapper" let:isSwiping>
				<Slide index={0} slideWidthPercent={100 / numSlides}>
					<div class="mt-3 mb-4 flex flex-col items-start gap-4 p-4">
						<!-- Slide 1 content -->
					</div>
				</Slide>

				<Slide index={1} slideWidthPercent={100 / numSlides} className="relative" let:active>
					<div class="z3 relative flex h-full! flex-col items-start gap-6 p-4">
						<!-- Slide 2 content -->
					</div>
					<!-- Optional visual effect on active slide -->
					{#if active && !isSwiping}
						<div transition:fade={{ duration: 500 }}>
							<CanvasBlobBackground alwaysInView blur={8} speed={0.3} className="absolute z1" style="top:0; right:0; left:0;" opacity={0.2} height={'50vh'} width={'100vw'} fadeOutBottom />
						</div>
					{/if}
				</Slide>
			</SlideWrapper>
		{/if}
	</div>

	{#if $device.desktop}
		<!-- ====== DESKTOP SIDEBAR/ACTION ====== -->
		<div id="summaryWrap" class="sticky-container flex flex-col" style="width:380px;">
			<!-- Desktop sidebar content and action button -->
		</div>
	{:else}
		<!-- ====== MOBILE ACTION BUTTON ====== -->
		<div id="summaryWrap" class="sticky-container bg-blur-nobg bottom-0 flex w-full! flex-col items-start px-3 py-2">
			<div class="dots-indicator AlignCenter">
				{#each Array(numSlides) as _, i}
					<span class="dot" class:active={mobileStep === i}></span>
				{/each}
			</div>
			<Button
				disabled={stepDisabled}
				text={mainActionText}
				validate="wrapContainer"
				kind="primary round"
				size="xl"
				className="w-full! opacity-100! mb-2"
				icon={mobileStep < numSlides - 1 ? 'arrow-right' : undefined}
				iconAlign="right"
				on:submit={handleSubmit}
			/>
		</div>
	{/if}
</div>
```

## Step Navigation Handler

```typescript
$: mainActionText = $device.desktop ? 'Confirm' : mobileStep < numSlides - 1 ? 'Continue' : 'Confirm';

const handleSubmit = async () => {
    if (!$device.desktop && mobileStep < numSlides - 1) {
        mobileStep++;
    } else {
        // Final action - implement your specific logic here
    }
};
```

## Required Mobile Styles

```css
@media (max-width: 992px) {
	#wrapContainer {
		flex-grow: 1;
		position: relative;
		display: flex;
		flex-direction: column;
		min-height: 0;
	}

	#summaryWrap {
		flex-shrink: 0;
		position: sticky;
		bottom: 0;
		z-index: 3;
		width: 100%;
	}

	.dots-indicator {
		display: flex;
		justify-content: center;
		align-items: center;
		gap: 8px;
		margin-bottom: 10px;
	}

	.dot {
		display: block;
		width: 8px;
		height: 8px;
		border-radius: 50%;
		border: 1px solid var(--bba-primary);
		background-color: transparent;
		transition: background-color 0.3s ease;
	}

	.dot.active {
		background: var(--bba-primary);
		border-color: var(--bba-primary);
	}

	:global(.uiSlideWrapper) {
		background: linear-gradient(320deg, rgba(9, 137, 249, 0.15) -100%, rgba(255, 255, 255, 0) 60%, var(--bg-frame) 100%);
	}
}
```

## Key Points

1. **Guard each loops** - Use `?? []` for arrays that might be undefined on HMR reload
2. **Slide validation** - SlideWrapper has `validate` prop that validates form before allowing swipe to next slide
3. **Button validation** - Use `validate="containerId"` on action buttons for form validation
4. **Clean state on destroy** - Reset `mobileStep` and route data in `onDestroy`
5. **Slide props** - Use `let:active` and `let:isSwiping` from Slide for conditional rendering

## Reference Implementations

- `src/lib/components/Payments3/Wizard.svelte` - 3 slide wizard
- `src/lib/components/Earn/NewInvestment.svelte` - 2 slide wizard
