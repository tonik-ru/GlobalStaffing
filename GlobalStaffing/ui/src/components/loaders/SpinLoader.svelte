<script lang="ts">
	export let size = 32;
	export let className = '';
</script>

<div class="cLoad_spin {className}" style={`width:${size}px;height:${size}px`}>
	<div class="inlineLoad p-r" style={`width:${size}px;height:${size}px`} />
</div>

<style>
	.inlineLoad:before {
		left: 0 !important;
		right: auto !important;
		top: 0 !important;
		width: 100% !important;
		height: 100% !important;
	}
	.inlineLoad:after {
		top: 0 !important;
		left: 0 !important;
		right: auto !important;
		width: 100% !important;
		height: 100% !important;
	}
</style>
