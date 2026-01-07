<script lang="ts">
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';

	export let size = 0.22;
	export let speed = '';
	export let height = 100;
	export let width = 86;
</script>

<div class="cubeLoader ns ni" class:reduced-motion={$reducedMotionStore} {...$$restProps}>
	<div class="cubeLoaderCont" style="transform: scale({size});height:{height}px;width:{width}px;">
		<div class="h1Container">
			<div class="cl_cube _h1 _w1 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w1 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w1 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w2 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w2 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w2 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w3 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w3 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h1 _w3 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>
		</div>

		<div class="h2Container">
			<div class="cl_cube _h2 _w1 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w1 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w1 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w2 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w2 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w2 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w3 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w3 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h2 _w3 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>
		</div>

		<div class="h3Container">
			<div class="cl_cube _h3 _w1 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w1 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w1 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w2 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w2 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w2 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w3 _l1" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w3 _l2" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>

			<div class="cl_cube _h3 _w3 _l3" style="animation-duration: {speed ? speed : '4s'};">
				<div class="cl_face cl_top" />
				<div class="cl_face cl_left" />
				<div class="cl_face cl_right" />
			</div>
		</div>
	</div>
</div>

<style>
	.cubeLoader {
		display: flex;
		justify-content: center;
		align-items: center;

		margin: 0;
		padding: 0;
	}
	.cubeLoaderCont {
		position: relative;
		height: 100px;
		width: 86px;
	}

	.cl_cube {
		position: absolute;
		width: 86px;
		height: 100px;
	}

	.cl_right {
		background: #0248f8;
		transform: rotate(-30deg) skewX(-30deg) translate(49px, 65px) scaleY(0.86);
	}

	.cl_left {
		background: #7305e0;
		transform: rotate(90deg) skewX(-30deg) scaleY(0.86) translate(25px, -50px);
	}

	.cl_top {
		background: #349feb;
		transform: rotate(210deg) skew(-30deg) translate(-75px, -22px) scaleY(0.86);
		z-index: 2;
	}

	.cl_face {
		height: 50px;
		width: 50px;
		position: absolute;
		transform-origin: 0 0;
	}

	._h1._w1._l1 {
		z-index: -1;
		animation-name: h1w1l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w1l1 {
		0% {
			transform: translate(0%, -100%);
		}
		14% {
			transform: translate(-50%, -125%);
		}
		28% {
			transform: translate(0%, -150%);
		}
		43% {
			transform: translate(0%, -200%);
		}
		57% {
			transform: translate(50%, -175%);
		}
		71% {
			transform: translate(0%, -150%);
		}
		85% {
			transform: translate(0%, -100%);
		}
		100% {
			transform: translate(0%, -100%);
		}
	}
	._h1._w1._l2 {
		z-index: -1;
		animation-name: h1w1l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w1l2 {
		0% {
			transform: translate(50%, -75%);
		}
		14% {
			transform: translate(50%, -75%);
		}
		28% {
			transform: translate(100%, -100%);
		}
		43% {
			transform: translate(100%, -150%);
		}
		57% {
			transform: translate(100%, -150%);
		}
		71% {
			transform: translate(50%, -125%);
		}
		85% {
			transform: translate(50%, -75%);
		}
		100% {
			transform: translate(50%, -75%);
		}
	}
	._h1._w1._l3 {
		z-index: -1;
		animation-name: h1w1l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w1l3 {
		0% {
			transform: translate(100%, -50%);
		}
		14% {
			transform: translate(150%, -25%);
		}
		28% {
			transform: translate(200%, -50%);
		}
		43% {
			transform: translate(200%, -100%);
		}
		57% {
			transform: translate(150%, -125%);
		}
		71% {
			transform: translate(100%, -100%);
		}
		85% {
			transform: translate(100%, -50%);
		}
		100% {
			transform: translate(100%, -50%);
		}
	}
	._h1._w2._l1 {
		z-index: -1;
		animation-name: h1w2l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w2l1 {
		0% {
			transform: translate(-50%, -75%);
		}
		14% {
			transform: translate(-100%, -100%);
		}
		28% {
			transform: translate(-100%, -100%);
		}
		43% {
			transform: translate(-100%, -150%);
		}
		57% {
			transform: translate(-50%, -125%);
		}
		71% {
			transform: translate(-50%, -125%);
		}
		85% {
			transform: translate(-50%, -75%);
		}
		100% {
			transform: translate(-50%, -75%);
		}
	}
	._h1._w2._l2 {
		z-index: -1;
		animation-name: h1w2l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w2l2 {
		0% {
			transform: translate(0%, -50%);
		}
		14% {
			transform: translate(0%, -50%);
		}
		28% {
			transform: translate(0%, -50%);
		}
		43% {
			transform: translate(0%, -100%);
		}
		57% {
			transform: translate(0%, -100%);
		}
		71% {
			transform: translate(0%, -100%);
		}
		85% {
			transform: translate(0%, -50%);
		}
		100% {
			transform: translate(0%, -50%);
		}
	}
	._h1._w2._l3 {
		z-index: -1;
		animation-name: h1w2l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w2l3 {
		0% {
			transform: translate(50%, -25%);
		}
		14% {
			transform: translate(100%, 0%);
		}
		28% {
			transform: translate(100%, 0%);
		}
		43% {
			transform: translate(100%, -50%);
		}
		57% {
			transform: translate(50%, -75%);
		}
		71% {
			transform: translate(50%, -75%);
		}
		85% {
			transform: translate(50%, -25%);
		}
		100% {
			transform: translate(50%, -25%);
		}
	}
	._h1._w3._l1 {
		z-index: -1;
		animation-name: h1w3l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w3l1 {
		0% {
			transform: translate(-100%, -50%);
		}
		14% {
			transform: translate(-150%, -75%);
		}
		28% {
			transform: translate(-200%, -50%);
		}
		43% {
			transform: translate(-200%, -100%);
		}
		57% {
			transform: translate(-150%, -75%);
		}
		71% {
			transform: translate(-100%, -100%);
		}
		85% {
			transform: translate(-100%, -50%);
		}
		100% {
			transform: translate(-100%, -50%);
		}
	}
	._h1._w3._l2 {
		z-index: -1;
		animation-name: h1w3l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w3l2 {
		0% {
			transform: translate(-50%, -25%);
		}
		14% {
			transform: translate(-50%, -25%);
		}
		28% {
			transform: translate(-100%, 0%);
		}
		43% {
			transform: translate(-100%, -50%);
		}
		57% {
			transform: translate(-100%, -50%);
		}
		71% {
			transform: translate(-50%, -75%);
		}
		85% {
			transform: translate(-50%, -25%);
		}
		100% {
			transform: translate(-50%, -25%);
		}
	}
	._h1._w3._l3 {
		z-index: -1;
		animation-name: h1w3l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h1w3l3 {
		0% {
			transform: translate(0%, 0%);
		}
		14% {
			transform: translate(50%, 25%);
		}
		28% {
			transform: translate(0%, 50%);
		}
		43% {
			transform: translate(0%, 0%);
		}
		57% {
			transform: translate(-50%, -25%);
		}
		71% {
			transform: translate(0%, -50%);
		}
		85% {
			transform: translate(0%, 0%);
		}
		100% {
			transform: translate(0%, 0%);
		}
	}
	._h2._w1._l1 {
		z-index: -2;
		animation-name: h2w1l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w1l1 {
		0% {
			transform: translate(0%, -50%);
		}
		14% {
			transform: translate(-50%, -75%);
		}
		28% {
			transform: translate(0%, -100%);
		}
		43% {
			transform: translate(0%, -100%);
		}
		57% {
			transform: translate(50%, -75%);
		}
		71% {
			transform: translate(0%, -50%);
		}
		85% {
			transform: translate(0%, -50%);
		}
		100% {
			transform: translate(0%, -50%);
		}
	}
	._h2._w1._l2 {
		z-index: -2;
		animation-name: h2w1l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w1l2 {
		0% {
			transform: translate(50%, -25%);
		}
		14% {
			transform: translate(50%, -25%);
		}
		28% {
			transform: translate(100%, -50%);
		}
		43% {
			transform: translate(100%, -50%);
		}
		57% {
			transform: translate(100%, -50%);
		}
		71% {
			transform: translate(50%, -25%);
		}
		85% {
			transform: translate(50%, -25%);
		}
		100% {
			transform: translate(50%, -25%);
		}
	}
	._h2._w1._l3 {
		z-index: -2;
		animation-name: h2w1l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w1l3 {
		0% {
			transform: translate(100%, 0%);
		}
		14% {
			transform: translate(150%, 25%);
		}
		28% {
			transform: translate(200%, 0%);
		}
		43% {
			transform: translate(200%, 0%);
		}
		57% {
			transform: translate(150%, -25%);
		}
		71% {
			transform: translate(100%, 0%);
		}
		85% {
			transform: translate(100%, 0%);
		}
		100% {
			transform: translate(100%, 0%);
		}
	}
	._h2._w2._l1 {
		z-index: -2;
		animation-name: h2w2l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w2l1 {
		0% {
			transform: translate(-50%, -25%);
		}
		14% {
			transform: translate(-100%, -50%);
		}
		28% {
			transform: translate(-100%, -50%);
		}
		43% {
			transform: translate(-100%, -50%);
		}
		57% {
			transform: translate(-50%, -25%);
		}
		71% {
			transform: translate(-50%, -25%);
		}
		85% {
			transform: translate(-50%, -25%);
		}
		100% {
			transform: translate(-50%, -25%);
		}
	}
	._h2._w2._l2 {
		z-index: -2;
		animation-name: h2w2l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w2l2 {
		0% {
			transform: translate(0%, 0%);
		}
		14% {
			transform: translate(0%, 0%);
		}
		28% {
			transform: translate(0%, 0%);
		}
		43% {
			transform: translate(0%, 0%);
		}
		57% {
			transform: translate(0%, 0%);
		}
		71% {
			transform: translate(0%, 0%);
		}
		85% {
			transform: translate(0%, 0%);
		}
		100% {
			transform: translate(0%, 0%);
		}
	}
	._h2._w2._l3 {
		z-index: -2;
		animation-name: h2w2l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w2l3 {
		0% {
			transform: translate(50%, 25%);
		}
		14% {
			transform: translate(100%, 50%);
		}
		28% {
			transform: translate(100%, 50%);
		}
		43% {
			transform: translate(100%, 50%);
		}
		57% {
			transform: translate(50%, 25%);
		}
		71% {
			transform: translate(50%, 25%);
		}
		85% {
			transform: translate(50%, 25%);
		}
		100% {
			transform: translate(50%, 25%);
		}
	}
	._h2._w3._l1 {
		z-index: -2;
		animation-name: h2w3l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w3l1 {
		0% {
			transform: translate(-100%, 0%);
		}
		14% {
			transform: translate(-150%, -25%);
		}
		28% {
			transform: translate(-200%, 0%);
		}
		43% {
			transform: translate(-200%, 0%);
		}
		57% {
			transform: translate(-150%, 25%);
		}
		71% {
			transform: translate(-100%, 0%);
		}
		85% {
			transform: translate(-100%, 0%);
		}
		100% {
			transform: translate(-100%, 0%);
		}
	}
	._h2._w3._l2 {
		z-index: -2;
		animation-name: h2w3l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w3l2 {
		0% {
			transform: translate(-50%, 25%);
		}
		14% {
			transform: translate(-50%, 25%);
		}
		28% {
			transform: translate(-100%, 50%);
		}
		43% {
			transform: translate(-100%, 50%);
		}
		57% {
			transform: translate(-100%, 50%);
		}
		71% {
			transform: translate(-50%, 25%);
		}
		85% {
			transform: translate(-50%, 25%);
		}
		100% {
			transform: translate(-50%, 25%);
		}
	}
	._h2._w3._l3 {
		z-index: -2;
		animation-name: h2w3l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h2w3l3 {
		0% {
			transform: translate(0%, 50%);
		}
		14% {
			transform: translate(50%, 75%);
		}
		28% {
			transform: translate(0%, 100%);
		}
		43% {
			transform: translate(0%, 100%);
		}
		57% {
			transform: translate(-50%, 75%);
		}
		71% {
			transform: translate(0%, 50%);
		}
		85% {
			transform: translate(0%, 50%);
		}
		100% {
			transform: translate(0%, 50%);
		}
	}
	._h3._w1._l1 {
		z-index: -3;
		animation-name: h3w1l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w1l1 {
		0% {
			transform: translate(0%, 0%);
		}
		14% {
			transform: translate(-50%, -25%);
		}
		28% {
			transform: translate(0%, -50%);
		}
		43% {
			transform: translate(0%, 0%);
		}
		57% {
			transform: translate(50%, 25%);
		}
		71% {
			transform: translate(0%, 50%);
		}
		85% {
			transform: translate(0%, 0%);
		}
		100% {
			transform: translate(0%, 0%);
		}
	}
	._h3._w1._l2 {
		z-index: -3;
		animation-name: h3w1l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w1l2 {
		0% {
			transform: translate(50%, 25%);
		}
		14% {
			transform: translate(50%, 25%);
		}
		28% {
			transform: translate(100%, 0%);
		}
		43% {
			transform: translate(100%, 50%);
		}
		57% {
			transform: translate(100%, 50%);
		}
		71% {
			transform: translate(50%, 75%);
		}
		85% {
			transform: translate(50%, 25%);
		}
		100% {
			transform: translate(50%, 25%);
		}
	}
	._h3._w1._l3 {
		z-index: -3;
		animation-name: h3w1l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w1l3 {
		0% {
			transform: translate(100%, 50%);
		}
		14% {
			transform: translate(150%, 75%);
		}
		28% {
			transform: translate(200%, 50%);
		}
		43% {
			transform: translate(200%, 100%);
		}
		57% {
			transform: translate(150%, 75%);
		}
		71% {
			transform: translate(100%, 100%);
		}
		85% {
			transform: translate(100%, 50%);
		}
		100% {
			transform: translate(100%, 50%);
		}
	}
	._h3._w2._l1 {
		z-index: -3;
		animation-name: h3w2l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w2l1 {
		0% {
			transform: translate(-50%, 25%);
		}
		14% {
			transform: translate(-100%, 0%);
		}
		28% {
			transform: translate(-100%, 0%);
		}
		43% {
			transform: translate(-100%, 50%);
		}
		57% {
			transform: translate(-50%, 75%);
		}
		71% {
			transform: translate(-50%, 75%);
		}
		85% {
			transform: translate(-50%, 25%);
		}
		100% {
			transform: translate(-50%, 25%);
		}
	}
	._h3._w2._l2 {
		z-index: -3;
		animation-name: h3w2l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w2l2 {
		0% {
			transform: translate(0%, 50%);
		}
		14% {
			transform: translate(0%, 50%);
		}
		28% {
			transform: translate(0%, 50%);
		}
		43% {
			transform: translate(0%, 100%);
		}
		57% {
			transform: translate(0%, 100%);
		}
		71% {
			transform: translate(0%, 100%);
		}
		85% {
			transform: translate(0%, 50%);
		}
		100% {
			transform: translate(0%, 50%);
		}
	}
	._h3._w2._l3 {
		z-index: -3;
		animation-name: h3w2l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w2l3 {
		0% {
			transform: translate(50%, 75%);
		}
		14% {
			transform: translate(100%, 100%);
		}
		28% {
			transform: translate(100%, 100%);
		}
		43% {
			transform: translate(100%, 150%);
		}
		57% {
			transform: translate(50%, 125%);
		}
		71% {
			transform: translate(50%, 125%);
		}
		85% {
			transform: translate(50%, 75%);
		}
		100% {
			transform: translate(50%, 75%);
		}
	}
	._h3._w3._l1 {
		z-index: -3;
		animation-name: h3w3l1;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w3l1 {
		0% {
			transform: translate(-100%, 50%);
		}
		14% {
			transform: translate(-150%, 25%);
		}
		28% {
			transform: translate(-200%, 50%);
		}
		43% {
			transform: translate(-200%, 100%);
		}
		57% {
			transform: translate(-150%, 125%);
		}
		71% {
			transform: translate(-100%, 100%);
		}
		85% {
			transform: translate(-100%, 50%);
		}
		100% {
			transform: translate(-100%, 50%);
		}
	}
	._h3._w3._l2 {
		z-index: -3;
		animation-name: h3w3l2;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w3l2 {
		0% {
			transform: translate(-50%, 75%);
		}
		14% {
			transform: translate(-50%, 75%);
		}
		28% {
			transform: translate(-100%, 100%);
		}
		43% {
			transform: translate(-100%, 150%);
		}
		57% {
			transform: translate(-100%, 150%);
		}
		71% {
			transform: translate(-50%, 125%);
		}
		85% {
			transform: translate(-50%, 75%);
		}
		100% {
			transform: translate(-50%, 75%);
		}
	}

	._h3._w3._l3 {
		z-index: -3;
		animation-name: h3w3l3;
		animation-timing-function: ease;

		animation-iteration-count: infinite;
	}

	@keyframes h3w3l3 {
		0% {
			transform: translate(0%, 100%);
		}
		14% {
			transform: translate(50%, 125%);
		}
		28% {
			transform: translate(0%, 150%);
		}
		43% {
			transform: translate(0%, 200%);
		}
		57% {
			transform: translate(-50%, 175%);
		}
		71% {
			transform: translate(0%, 150%);
		}
		85% {
			transform: translate(0%, 100%);
		}
		100% {
			transform: translate(0%, 100%);
		}
	}

	.cubeLoader.reduced-motion .cl_cube {
		animation: none;
	}
</style>
