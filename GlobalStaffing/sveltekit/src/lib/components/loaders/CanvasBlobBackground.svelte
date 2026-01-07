<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import InView from '$components/elements/InView.svelte';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';

	export let width: number | string = 100;
	export let height: number | string = 100;
	export let speed: number = 0.7;
	export let className = '';
	export let opacity: number = 1;
	export let blur: number = 7;
	export let fadeOutBottom: boolean = false;
	export let alwaysInView: boolean = false;
	export let color1: string = '#6047f8';
	export let color2: string = '#1658ff';
	export let color3: string = '#ffffff';

	let canvas: HTMLCanvasElement;
	let ctx: CanvasRenderingContext2D;
	let blobArray: Blob[] = [];
	let animationId: number;
	let resizeTimeout: ReturnType<typeof setTimeout>;
	let mounted = false;
	let containerDiv: HTMLDivElement;
	$: containerStyle = '';
	let currentSpeed = speed;
	let isAnimating = false;
	$: initVersion = 0;

	class Blob {
		ctx: CanvasRenderingContext2D;
		x: number;
		y: number;
		radiusX: number;
		radiusY: number;
		rotation: number;
		color: string;
		dx: number;
		dy: number;
		baseDx: number;
		baseDy: number;
		currentSpeed: number;

		constructor({
			ctx,
			x,
			y,
			radiusX,
			radiusY,
			rotation,
			color,
			speed
		}: {
			ctx: CanvasRenderingContext2D;
			x: number;
			y: number;
			radiusX: number;
			radiusY: number;
			rotation: number;
			color: string;
			speed: number;
		}) {
			this.ctx = ctx;
			this.x = x;
			this.y = y;
			this.radiusX = radiusX;
			this.radiusY = radiusY;
			this.rotation = rotation;
			this.color = color;
			this.currentSpeed = speed;

			// Store base velocity values
			this.baseDx = (Math.random() - 0.5) * 1.7;
			this.baseDy = (Math.random() - 0.5) * 1.7;

			// Apply current speed
			this.dx = this.baseDx * this.currentSpeed;
			this.dy = this.baseDy * this.currentSpeed;
		}

		update(canvasWidth: number, canvasHeight: number) {
			if (this.x > canvasWidth || this.x < 0) {
				this.dx = -this.dx;
				this.baseDx = -this.baseDx;
			}

			if (this.y > canvasHeight || this.y < 0) {
				this.dy = -this.dy;
				this.baseDy = -this.baseDy;
			}

			this.x += this.dx;
			this.y += this.dy;
		}

		updateSpeed(newSpeed: number) {
			this.currentSpeed = newSpeed;
			this.dx = this.baseDx * this.currentSpeed;
			this.dy = this.baseDy * this.currentSpeed;
		}

		draw() {
			this.ctx.globalCompositeOperation = 'soft-light';
			this.ctx.beginPath();
			this.ctx.ellipse(this.x, this.y, this.radiusX, this.radiusY, this.rotation, 0, Math.PI * 2);
			this.ctx.fillStyle = this.color;
			this.ctx.fill();
		}
	}

	function getRandomInt(min: number, max: number) {
		min = Math.ceil(min);
		max = Math.floor(max);
		return Math.floor(Math.random() * (max - min) + min);
	}

	function formatSize(size: number | string): string {
		if (typeof size === 'number') {
			return `${size}px`;
		}

		if (size.endsWith('%') || size.endsWith('px') || size.endsWith('vh') || size.endsWith('vw') || size.endsWith('em') || size.endsWith('rem')) {
			return size;
		}

		return `${size}px`;
	}

	function parseSize(size: number | string, containerSize: number): number {
		if (typeof size === 'number') {
			return size;
		}

		if (size.endsWith('%')) {
			return (parseFloat(size) / 100) * containerSize;
		}

		if (size.endsWith('px')) {
			return parseFloat(size);
		}

		return parseFloat(size);
	}

	function updateCanvasSize() {
		if (!canvas || !containerDiv) return null;

		// Update container style to match width and height props
		containerStyle = `width: ${formatSize(width)}; height: ${formatSize(height)}; opacity: ${opacity};`;

		// For canvas, we need to get the actual pixel dimensions
		const containerRect = containerDiv.getBoundingClientRect();
		const containerWidth = containerRect.width;
		const containerHeight = containerRect.height;

		const canvasWidth = parseSize(width, containerWidth);
		const canvasHeight = parseSize(height, containerHeight);

		canvas.width = canvasWidth;
		canvas.height = canvasHeight;

		return { width: canvasWidth, height: canvasHeight };
	}

	function updateBlobSpeed(newSpeed: number) {
		if (blobArray.length) {
			blobArray.forEach((blob) => blob.updateSpeed(newSpeed));
		}
		currentSpeed = newSpeed;
	}

	const FPS = 60;
	let lastTimestamp = 0;

	function render(timestamp: number) {
		if (!mounted || !canvas || !ctx) {
			isAnimating = false;
			return;
		}

		if ($reducedMotionStore) {
			isAnimating = false;
			return;
		}

		animationId = window.requestAnimationFrame(render);
		if (timestamp - lastTimestamp < 1000 / FPS) return;

		const canvasWidth = canvas.width;
		const canvasHeight = canvas.height;

		if (canvasWidth === 0 || canvasHeight === 0) {
			return;
		}

		ctx.clearRect(0, 0, canvasWidth, canvasHeight);

		blobArray.forEach((blob) => {
			blob.update(canvasWidth, canvasHeight);
			ctx.save();
			ctx.translate(blob.dx, blob.dy);
			blob.draw();
			ctx.restore();
		});

		lastTimestamp = timestamp;
	}

	function startAnimation() {
		if (isAnimating) return;

		if ($reducedMotionStore) {
			renderStaticFrame();
			return;
		}

		isAnimating = true;
		animationId = window.requestAnimationFrame(render);
	}

	function renderStaticFrame() {
		if (!mounted || !canvas || !ctx) return;

		const canvasWidth = canvas.width;
		const canvasHeight = canvas.height;

		if (canvasWidth === 0 || canvasHeight === 0) return;

		ctx.clearRect(0, 0, canvasWidth, canvasHeight);

		blobArray.forEach((blob) => {
			ctx.save();
			ctx.translate(blob.dx, blob.dy);
			blob.draw();
			ctx.restore();
		});
	}

	function initCanvas() {
		if (!canvas || !ctx) return;
		const canvasVersion = parseInt(canvas.getAttribute('data-v') || '0');
		if (canvasVersion === initVersion && initVersion > 0) return;
		const isAndroid = typeof navigator !== 'undefined' && /Android/i.test(navigator.userAgent);

		const dimensions = updateCanvasSize();
		if (!dimensions) return;

		// Clear previous blobs
		blobArray = [];

		const canvasWidth = dimensions.width;
		const canvasHeight = dimensions.height;

		if (canvasWidth === 0 || canvasHeight === 0) {
			return;
		}

		// Pink
		for (let i = 0; i < 6; i++) {
			blobArray.push(
				new Blob({
					ctx,
					x: getRandomInt(0, canvasWidth),
					y: getRandomInt(0, canvasHeight),
					radiusX: getRandomInt(Math.max(10, canvasWidth / 7), Math.max(20, canvasWidth / 3)),
					radiusY: getRandomInt(Math.max(10, canvasHeight / 7), Math.max(20, canvasHeight / 3)),
					rotation: Math.PI * getRandomInt(0, 20) * 0.1,
					color: color1,
					speed: currentSpeed
				})
			);
		}

		// Blue
		for (let i = 0; i < 5; i++) {
			blobArray.push(
				new Blob({
					ctx,
					x: getRandomInt(0, canvasWidth),
					y: getRandomInt(0, canvasHeight),
					radiusX: getRandomInt(Math.max(5, canvasWidth / 8), Math.max(15, canvasWidth / 4)),
					radiusY: getRandomInt(Math.max(5, canvasHeight / 8), Math.max(15, canvasHeight / 4)),
					rotation: Math.PI * getRandomInt(0, 20) * 0.1,
					color: color2,
					speed: currentSpeed
				})
			);
		}

		// White
		for (let i = 0; i < 4; i++) {
			blobArray.push(
				new Blob({
					ctx,
					x: getRandomInt(0, canvasWidth),
					y: getRandomInt(0, canvasHeight),
					radiusX: getRandomInt(Math.max(3, canvasWidth / 12), Math.max(10, canvasWidth / 8)),
					radiusY: getRandomInt(Math.max(3, canvasHeight / 12), Math.max(10, canvasHeight / 8)),
					rotation: Math.PI * getRandomInt(0, 20) * 0.1,
					color: color3,
					speed: currentSpeed
				})
			);
		}
		// Start animation

		startAnimation();
		initVersion++;
	}

	function backgroundMove(coordinates: { x: number; y: number }) {
		if (!canvas) return;

		canvas.style.transform = `scale(1.3) translate(calc(-50% + ${coordinates.x}%), calc(-50% + ${coordinates.y}%))`;
	}

	function handleDeviceOrientation(event: DeviceOrientationEvent) {
		if (!canvas) return;

		const deviceRot = {
			x: event.gamma || 0,
			y: event.beta || 0
		};
		const relPosC = {
			x: (deviceRot.x / 90) * 100 * 0.3,
			y: (Math.abs(deviceRot.y / 180) * 100 - 50) * 0.3
		};
		backgroundMove(relPosC);
	}

	onMount(() => {
		mounted = true;
		currentSpeed = speed;
		if (canvas) {
			ctx = canvas.getContext('2d') as CanvasRenderingContext2D;

			if (ctx) {
				initCanvas();
			}

			// window.addEventListener('resize', handleResize);

			// Check if device supports orientation events and is a touch device
			if (window.DeviceOrientationEvent && 'ontouchstart' in window) {
				window.addEventListener('deviceorientation', handleDeviceOrientation);
			}
		}
	});

	onDestroy(() => {
		mounted = false;
		isAnimating = false;
		if (animationId) {
			window.cancelAnimationFrame(animationId);
		}
		// if (resizeTimeout) {
		// 	clearTimeout(resizeTimeout);
		// }
		// window.removeEventListener('resize', handleResize);
		window.removeEventListener('deviceorientation', handleDeviceOrientation);
	});

	$: if (mounted && canvas && ctx && (width || height)) {
		initCanvas();
	}

	$: if (mounted && canvas && ctx && speed !== currentSpeed) {
		updateBlobSpeed(speed);
	}

	$: if ($reducedMotionStore) {
		stopAnimation();
		renderStaticFrame();
	} else if (mounted && canvas && ctx) {
		startAnimation();
	}

	const handleInView = () => {
		if ($reducedMotionStore) {
			renderStaticFrame();
		} else {
			startAnimation();
			updateBlobSpeed(speed);
		}
	};

	const handleOutView = () => {
		stopAnimation();
	};

	function stopAnimation() {
		isAnimating = false;
		if (animationId) {
			window.cancelAnimationFrame(animationId);
		}
	}
</script>

<div id="backgroundContainer" bind:this={containerDiv} class="{className} ni" class:fadeOutBottom {...$$restProps} style="{$$props.style}; {containerStyle}">
	<InView on:inView={handleInView} on:outView={handleOutView} disabled={alwaysInView}>
		<canvas bind:this={canvas} id="background" style="filter: blur(min({blur}vw, {blur}vh));" data-v={initVersion}></canvas>
	</InView>
</div>

<style>
	#backgroundContainer {
		position: relative;
		overflow: hidden;
	}

	#background {
		position: absolute;
		top: 50%;
		left: 50%;
		/* filter: blur(min(7vw, 7vh)); */
		transform: scale(1.3) translate(-50%, -50%);
		transform-origin: top left;
		width: 100%;
		height: 100%;
	}

	#backgroundContainer.fadeOutBottom {
		mask-image: linear-gradient(to bottom, black 0%, black calc(100% - 100px), transparent 100%);
	}
</style>
