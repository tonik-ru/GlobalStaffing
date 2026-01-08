<script lang="ts">
	import { onMount } from 'svelte';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';

	export let width: string | number = 600;
	export let height: string | number = 600;
	export let className = '';
	export let opacity = 1;
	export let speed = 0.15; // Animation speed multiplier
	export let style: string = '';
	export let mouseEffectSize = 200; // Mouse interaction radius in pixels

	let canvas: HTMLCanvasElement;
	let ctx: CanvasRenderingContext2D;
	let animationId: number;

	// Defined constants to set up our point grid and motion
	let POINT_MIN_SIZE = 0.3;
	let POINT_MAX_SIZE = 1.5;
	let POINT_SPACING = 12;
	let MOTION_F_X = 0.2;
	let MOTION_F_Y = 0.3;
	let HEIGHT_VARIANCE = 30;
	let BASE_SPEED = -0.002;

	// Derived constants
	let POINT_RANGE: number;
	let POINT_COLS: number;
	let POINT_ROWS: number;
	const R_360 = 2 * Math.PI;

	// Canvas dimensions
	let canvasWidth: number;
	let canvasHeight: number;

	// Mouse interaction
	let mouseX = -1000; // Start off-screen
	let mouseY = -1000; // Start off-screen
	let prevMouseX = -1000; // Previous mouse position for direction
	let prevMouseY = -1000;
	let mouseVelocityX = 0; // Mouse velocity for effect shape
	let mouseVelocityY = 0;
	let mouseStrength = 40; // Reduced strength for heavier feel
	let isMouseOnCanvas = false; // Track if mouse is on canvas

	// Smooth return animation system
	let dotDisplacements: Map<string, { dx: number; dy: number; decay: number; isMouseEffect: boolean }> = new Map();
	const returnSpeed = 0.03; // Slower return for denser feel
	const mouseReturnSpeed = 0.015; // Much slower return for mouse-affected dots

	function setupCanvas() {
		if (!canvas) return;

		// Calculate dimensions - treat numbers as pixels
		canvasWidth =
			typeof width === 'number'
				? width
				: typeof width === 'string' && width.includes('%')
					? 800 // Default assumption for percentage width
					: parseInt(width);

		canvasHeight = typeof height === 'number' ? height : parseInt(height.toString());

		// Get the actual display size
		const rect = canvas.getBoundingClientRect();
		const displayWidth = rect.width;
		const displayHeight = rect.height;

		// Set canvas resolution to match display size
		canvas.width = displayWidth;
		canvas.height = displayHeight;

		ctx = canvas.getContext('2d')!;

		// Calculate derived constants based on actual canvas size
		POINT_RANGE = POINT_MAX_SIZE - POINT_MIN_SIZE;
		POINT_COLS = Math.floor((canvas.width - POINT_SPACING) / (POINT_MIN_SIZE + POINT_SPACING));
		POINT_ROWS = Math.floor((canvas.height - POINT_SPACING) / (POINT_MIN_SIZE + POINT_SPACING));

		if (!animationId) {
			startAnimation();
		}
	}

	// Converts a number from -1 to 1 into a number from 0 to <value>
	function normalize(sine: number, value: number): number {
		return value * 0.5 + sine * (value * 0.5);
	}

	// Return a value between -1 and 1 for a given timestamp and co-ordinate
	function calcWave(t: number, x: number, y: number): number {
		const sx = Math.sin(x * MOTION_F_X + t);
		const sy = Math.cos(y * MOTION_F_Y + t);
		return Math.sin(sx + sy + t);
	}

	// Return an rgb color for a value between -1 and 1
	function calcColor(v: number): string {
		const r = Math.round(normalize(v * 0.7, 200)) + 55;
		const g = Math.round(normalize(v, 64));
		const b = Math.round(255 - r * 0.9);
		const a = opacity;
		return `rgba(${r},${g},${b},${a})`;
	}

	// Main render method
	function render(): void {
		// Clear the canvas (transparent background)
		ctx.clearRect(0, 0, canvas.width, canvas.height);

		// Use the current timestamp as a modifier for our calculations
		const t = BASE_SPEED * speed * Date.now();

		// Gradually move mouse off-screen when it leaves canvas
		if (!isMouseOnCanvas) {
			// Move mouse position away from canvas gradually to prevent snapping
			const offScreenX = -1000;
			const offScreenY = -1000;
			const moveSpeed = 10.008; // Much slower transition to prevent ripple

			mouseX += (offScreenX - mouseX) * moveSpeed;
			mouseY += (offScreenY - mouseY) * moveSpeed;

			// Consider mouse fully off-screen when close enough
			if (Math.abs(mouseX - offScreenX) < 10 && Math.abs(mouseY - offScreenY) < 10) {
				mouseX = offScreenX;
				mouseY = offScreenY;
			}
		}

		// Apply velocity decay for smooth oval transitions
		mouseVelocityX *= 0.9;
		mouseVelocityY *= 0.9;

		// Iterate the point grid and draw a circle at a specific size, color
		// and offset for each co-ordinate
		for (let y = 0; y < POINT_ROWS; y++) {
			for (let x = 0; x < POINT_COLS; x++) {
				// Skip the first row so we have some vertical room for Y shifting
				if (y === 0) continue;

				// Calculate a -1 .. 1 value for the current time and co-ord
				const f = calcWave(t, x, y);

				// Derive a colour, size and Y offset based on it
				const col = calcColor(f);
				const s = POINT_MIN_SIZE + normalize(f, POINT_RANGE);
				const oy = normalize(f, HEIGHT_VARIANCE);

				// Work out the base animated position on the canvas
				const baseX = POINT_SPACING + (POINT_MIN_SIZE + POINT_SPACING) * x;
				const baseY = POINT_SPACING + (POINT_MIN_SIZE + POINT_SPACING) * y - oy;

				// Create unique key for this dot
				const dotKey = `${x}-${y}`;

				// Get current displacement or create new one
				let displacement = dotDisplacements.get(dotKey) || { dx: 0, dy: 0, decay: 1, isMouseEffect: false };

				// Calculate mouse interaction effect with elongated tail shape
				const dx = baseX - mouseX;
				const dy = baseY - mouseY;

				// Calculate mouse movement direction and speed
				const moveSpeed = Math.sqrt(mouseVelocityX * mouseVelocityX + mouseVelocityY * mouseVelocityY);
				const normalizedSpeed = Math.min(moveSpeed / 5, 1); // Normalize speed to 0-1

				let influence = 0;

				if (moveSpeed > 0.3) {
					// Mouse is moving - create elongated tail shape
					const moveAngle = Math.atan2(mouseVelocityY, mouseVelocityX);

					// Distance from mouse position
					const distanceFromMouse = Math.sqrt(dx * dx + dy * dy);

					// Calculate position relative to movement direction
					const dotAngle = Math.atan2(dy, dx);
					const angleDiff = Math.abs(dotAngle - (moveAngle + Math.PI)); // Angle to tail direction

					// Head area (circular around mouse)
					const headRadius = mouseEffectSize * 0.6;
					if (distanceFromMouse < headRadius) {
						influence = (1 - distanceFromMouse / headRadius) * 0.4;
					}
					// Tail area (elongated behind mouse movement)
					else if (angleDiff < Math.PI / 3 && distanceFromMouse < mouseEffectSize * 6) {
						// Increased from 3 to 6 for longer trail
						// Check if point is in the tail cone behind the mouse
						const tailLength = mouseEffectSize * (4 + normalizedSpeed * 4); // Increased from (2 + normalizedSpeed * 2) for much longer tail
						const tailWidth = mouseEffectSize * (0.8 - (distanceFromMouse / tailLength) * 0.7); // Adjusted taper

						// Project point onto movement direction
						const projectedDistance = distanceFromMouse * Math.cos(angleDiff);
						const perpendicularDistance = distanceFromMouse * Math.sin(angleDiff);

						if (projectedDistance > 0 && projectedDistance < tailLength && perpendicularDistance < tailWidth) {
							// Calculate influence based on position in tail
							const tailPosition = projectedDistance / tailLength;
							const widthInfluence = 1 - perpendicularDistance / tailWidth;
							const lengthInfluence = Math.pow(1 - tailPosition, 3); // Stronger near head, weaker at tip (increased power for more dramatic falloff)
							influence = widthInfluence * lengthInfluence * 0.15 * normalizedSpeed;
						}
					}
				} else {
					// Mouse is stationary or moving slowly - use small circular effect
					const distanceToMouse = Math.sqrt(dx * dx + dy * dy);
					const staticRadius = mouseEffectSize * 0.5;
					if (distanceToMouse < staticRadius) {
						influence = (1 - distanceToMouse / staticRadius) * 0.25;
					}
				}

				// Apply the calculated influence with consistent force direction
				if (influence > 0.01) {
					// Push away from mouse position
					const angle = Math.atan2(dy, dx);
					const force = influence * mouseStrength;
					const newDx = Math.cos(angle) * force;
					const newDy = Math.sin(angle) * force;

					// Update displacement smoothly
					if (displacement.dx === 0 && displacement.dy === 0) {
						// First time affecting this dot
						displacement = { dx: newDx, dy: newDy, decay: 1, isMouseEffect: true };
					} else {
						// Smooth transition for existing displacement
						displacement.dx = displacement.dx * 0.7 + newDx * 0.3;
						displacement.dy = displacement.dy * 0.7 + newDy * 0.3;
						displacement.decay = 1;
						displacement.isMouseEffect = true;
					}
					dotDisplacements.set(dotKey, displacement);
				} else {
					// Not in effect area - gradually reduce displacement
					if (displacement.decay > 0) {
						const currentReturnSpeed = displacement.isMouseEffect ? mouseReturnSpeed : returnSpeed;

						// Gradually reduce displacement magnitude
						displacement.dx *= 1 - currentReturnSpeed;
						displacement.dy *= 1 - currentReturnSpeed;
						displacement.decay -= currentReturnSpeed;

						// Remove displacement when it's small enough
						if (Math.abs(displacement.dx) < 0.1 && Math.abs(displacement.dy) < 0.1) {
							dotDisplacements.delete(dotKey);
							displacement = { dx: 0, dy: 0, decay: 0, isMouseEffect: false };
						} else {
							dotDisplacements.set(dotKey, displacement);
						}
					}
				}

				// Apply displacement to the animated position (not the base position)
				const finalX = baseX + displacement.dx;
				const finalY = baseY + displacement.dy;

				// Draw a circle at that size and color
				ctx.beginPath();
				ctx.fillStyle = col;
				ctx.arc(finalX, finalY, s, 0, R_360);
				ctx.fill();
			}
		}

		// Note: Trail dots rendering removed to eliminate ripple effect
	}

	function renderStaticFrame() {
		if (!canvas || !ctx) return;
		render();
	}

	// Main loop
	function animate(): void {
		render();
		animationId = requestAnimationFrame(animate);
	}

	function startAnimation() {
		if (animationId) {
			cancelAnimationFrame(animationId);
		}
		if ($reducedMotionStore) {
			renderStaticFrame();
			return;
		}
		animationId = requestAnimationFrame(animate);
	}

	function stopAnimation() {
		if (animationId) {
			cancelAnimationFrame(animationId);
			animationId = 0;
		}
	}

	// Mouse interaction handlers
	function handleMouseMove(event: MouseEvent) {
		if (!canvas || $reducedMotionStore) return;
		const rect = canvas.getBoundingClientRect();
		const newMouseX = event.clientX - rect.left;
		const newMouseY = event.clientY - rect.top;

		// Scale mouse position to canvas resolution
		const scaleX = canvas.width / rect.width;
		const scaleY = canvas.height / rect.height;
		const scaledX = newMouseX * scaleX;
		const scaledY = newMouseY * scaleY;

		// Calculate velocity
		if (isMouseOnCanvas) {
			mouseVelocityX = scaledX - mouseX;
			mouseVelocityY = scaledY - mouseY;
		}

		// Store previous position
		prevMouseX = mouseX;
		prevMouseY = mouseY;

		mouseX = scaledX;
		mouseY = scaledY;
		isMouseOnCanvas = true;
	}

	function handleMouseLeave() {
		if ($reducedMotionStore) return;
		// Mark mouse as off canvas but don't instantly change position
		isMouseOnCanvas = false;

		// Don't instantly change return speeds - let them transition naturally
		// The gradual mouse position movement will naturally reduce influence over time
	}

	function handleMouseEnter() {
		if ($reducedMotionStore) return;
		isMouseOnCanvas = true;
	}

	onMount(() => {
		setupCanvas();

		return () => {
			if (animationId) {
				cancelAnimationFrame(animationId);
			}
		};
	});

	$: if ($reducedMotionStore) {
		stopAnimation();
		renderStaticFrame();
	} else if (canvas && ctx) {
		startAnimation();
	}
</script>

<canvas
	bind:this={canvas}
	class="grid-waves-background {className}"
	style="width: {typeof width === 'number' ? width + 'px' : width}; height: {typeof height === 'number' ? height + 'px' : height}; {style}"
	on:mousemove={handleMouseMove}
	on:mouseleave={handleMouseLeave}
	on:mouseenter={handleMouseEnter}
></canvas>

<style>
	.grid-waves-background {
		position: relative;
		background: transparent;
		pointer-events: auto;
		display: block;
	}
</style>
