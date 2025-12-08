<script lang="ts">
	import { onMount, onDestroy } from 'svelte';
	import { SequencerStore, SequencerCanvasStore, SequencerUIStore, SequencerService, SequencerData, ePortType } from './services';
	import SideModal from '$components/elements/SideModal.svelte';
	import Input from '$components/elements/Input.svelte';

	// Constants
	const SERVICE = new SequencerService();
	const DATA = new SequencerData();

	// Canvas ref
	let canvas: HTMLDivElement; // Canvas container

	onMount(() => {
		SERVICE.mount(canvas);
	});

	onDestroy(() => {
		SERVICE.destroy();
	});
</script>

<div id="sequencerEditor" class="editor-shell">
	<div class="toolbar ns bg-blur p-2 b-r">
		<button
			class="btn btn-primary light btn-sm t-6"
			on:click={() =>
				SERVICE.addNode({
					id: SERVICE.uuid(),
					type: 'default',
					label: 'New Node',
					position: { x: -($SequencerCanvasStore.transform.x - 200) / $SequencerCanvasStore.transform.z, y: -($SequencerCanvasStore.transform.y - 200) / $SequencerCanvasStore.transform.z },
					inputs: [{ id: 'in', label: 'In' }],
					outputs: [{ id: 'out', label: 'Out' }]
				})}
		>
			+ Add Node
		</button>
		<div class="hint fs80 t-5">Space+Drag to Pan • Wheel to Zoom</div>
	</div>

	<!-- Canvas -->
	<div
		class="canvas"
		bind:this={canvas}
		on:wheel={SERVICE.onWheel}
		on:pointerdown={SERVICE.onPointerDown}
		on:pointermove={SERVICE.onPointerMove}
		on:pointerup={SERVICE.onPointerUp}
		on:pointerleave={SERVICE.onPointerUp}
		on:contextmenu|preventDefault
		role="presentation"
	>
		<!-- Transform Layer -->
		<div class="transform-layer" style:transform={`translate(${$SequencerCanvasStore.transform.x}px, ${$SequencerCanvasStore.transform.y}px) scale(${$SequencerCanvasStore.transform.z})`}>
			<!-- Grid Background -->
			<svg class="background-grid" width="100%" height="100%">
				<defs>
					<pattern id="grid" width={DATA.GRID_SIZE} height={DATA.GRID_SIZE} patternUnits="userSpaceOnUse">
						<circle cx="1" cy="1" r="1" />
					</pattern>
				</defs>
				<rect x="-50000" y="-50000" width="100000" height="100000" fill="url(#grid)" />
			</svg>

			<!-- Connections Layer -->
			<svg class="connections-layer">
				<!-- Existing Connections -->
				{#each Object.values($SequencerStore.connections || {}) as conn (conn.id)}
					{@const start = SERVICE.getPortPosition(conn.source, conn.sourceHandle, ePortType.Output)}
					{@const end = SERVICE.getPortPosition(conn.target, conn.targetHandle, ePortType.Input)}
					<path d={SERVICE.getBezierPath(start.x, start.y, end.x, end.y)} class="connection" style="z-index: 1;" />
				{/each}

				<!-- Active Creation Line -->
				{#if $SequencerCanvasStore.connectionStart}
					<path
						d={SERVICE.getBezierPath(
							$SequencerCanvasStore.connectionStart.x,
							$SequencerCanvasStore.connectionStart.y,
							$SequencerCanvasStore.connectionCurrent.x,
							$SequencerCanvasStore.connectionCurrent.y
						)}
						class="connection active"
					/>
				{/if}
			</svg>

			<!-- Nodes Layer -->
			<div class="nodes-layer">
				{#each Object.values($SequencerStore.nodes || {}) as node (node.id)}
					<div
						class="node {$SequencerCanvasStore.selection.has(node.id) ? 'selected' : ''}"
						style:transform={`translate(${node.position.x}px, ${node.position.y}px)`}
						style:width="{node.width || DATA.NODE_WIDTH}px"
						on:pointerdown={(e) => SERVICE.onNodePointerDown(e, node.id)}
						role="button"
						tabindex="0"
					>
						<div class="node-header">
							<span class="node-title">{node.label}</span>
						</div>

						<div class="node-body">
							<!-- Inputs -->
							{#if node.inputs.length > 0}
								<div class="ports inputs">
									{#each node.inputs as port (port.id)}
										<div class="port-row input">
											<div
												class="port-handle {$SequencerCanvasStore.closestPort?.nodeId === node.id && $SequencerCanvasStore.closestPort?.portId === port.id ? 'highlight' : ''}"
												on:pointerdown={(e) => SERVICE.onPortPointerDown(e, node.id, port.id, ePortType.Input)}
												role="button"
												tabindex="0"
											></div>
											<span class="port-label">{port.label}</span>
										</div>
									{/each}
								</div>
							{/if}

							<!-- Outputs -->
							{#if node.outputs.length > 0}
								<div class="ports outputs">
									{#each node.outputs as port (port.id)}
										<div class="port-row output">
											<span class="port-label">{port.label}</span>
											<div
												class="port-handle {$SequencerCanvasStore.closestPort?.nodeId === node.id && $SequencerCanvasStore.closestPort?.portId === port.id ? 'highlight' : ''}"
												on:pointerdown={(e) => SERVICE.onPortPointerDown(e, node.id, port.id, ePortType.Output)}
												role="button"
												tabindex="0"
											></div>
										</div>
									{/each}
								</div>
							{/if}
						</div>
					</div>
				{/each}
			</div>

			<!-- Selection Box -->
			{#if $SequencerCanvasStore.selectionBox}
				<div
					class="selection-box"
					style:left="{$SequencerCanvasStore.selectionBox.w > 0 ? $SequencerCanvasStore.selectionBox.x : $SequencerCanvasStore.selectionBox.x + $SequencerCanvasStore.selectionBox.w}px"
					style:top="{$SequencerCanvasStore.selectionBox.h > 0 ? $SequencerCanvasStore.selectionBox.y : $SequencerCanvasStore.selectionBox.y + $SequencerCanvasStore.selectionBox.h}px"
					style:width="{Math.abs($SequencerCanvasStore.selectionBox.w)}px"
					style:height="{Math.abs($SequencerCanvasStore.selectionBox.h)}px"
				></div>
			{/if}
		</div>
	</div>
</div>

{#if $SequencerUIStore.openNodeModal}
	<SideModal id="sequencer-node-modal" open={$SequencerUIStore.openNodeModal} title="Node Properties" overlay={false} closeClickOutside on:close={SERVICE.closeNodeModal} action={false}>
		<div class="d-flex">
			<Input label="Node Name" />
		</div>
	</SideModal>
{/if}

<style>
	/* --- Shell --- */
	.editor-shell {
		width: 100%;
		height: 100%;
		display: flex;
		flex-direction: column;
		background: #f1f2f3;
		position: relative;
		overflow: hidden;
	}

	.background-grid #grid circle {
		fill: rgb(155 160 163 / 35%) !important;
	}
	:global(html[data-theme='dark']) .editor-shell {
		background: #111315;
	}
	:global(html[data-theme='dark']) .background-grid #grid circle {
		fill: rgb(155 160 163 / 20%) !important;
	}

	.toolbar {
		position: absolute;
		top: 10px;
		left: 10px;
		z-index: 100;
		display: flex;
		align-items: center;
		gap: 12px;
		pointer-events: none; /* Let clicks pass through if not on buttons */
	}

	.toolbar > * {
		pointer-events: auto;
	}

	.hint {
		color: var(--text-muted);
		/* background: var(--bg-frame-alt);
		padding: 4px 8px; */
		border-radius: 4px;
	}

	/* --- Canvas --- */
	.canvas {
		flex: 1;
		width: 100%;
		height: 100%;
		cursor: grab;
		position: relative;
		overflow: hidden;
	}

	.canvas:active {
		cursor: grabbing;
	}

	.transform-layer {
		transform-origin: 0 0;
		width: 100%;
		height: 100%;
		pointer-events: none; /* Let events hit grid/nodes */
	}

	.background-grid {
		position: absolute;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;
		pointer-events: auto;
		z-index: 0;
		overflow: visible;
	}

	/* --- Connections --- */
	.connections-layer {
		position: absolute;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;
		overflow: visible;
		z-index: 1;
		pointer-events: none;
	}

	.connection {
		fill: none;
		stroke: #9faaba;
		stroke-width: 2px;
		pointer-events: visibleStroke;
	}

	.connection.active {
		stroke: #3b82f6;
		stroke-dasharray: 5, 5;
		animation: dash 1s linear infinite;
	}

	@keyframes dash {
		to {
			stroke-dashoffset: -10;
		}
	}

	/* --- Nodes --- */
	.nodes-layer {
		position: absolute;
		top: 0;
		left: 0;
		width: 100%;
		height: 100%;
		z-index: 2;
		pointer-events: none;
	}

	.node {
		position: absolute;
		/* background: #1e293b;
		border: 1px solid #334155; */
		backdrop-filter: blur(10px);
		background: rgba(206, 211, 255, 0.075);
		border-radius: 8px;
		box-shadow:
			0 4px 6px 0px rgba(5, 6, 25, 0.068),
			0 2px 4px -1px rgba(31, 41, 64, 0.03);
		color: var(--text-color);
		pointer-events: auto;
		display: flex;
		flex-direction: column;
		user-select: none;
	}
	:global(html[data-theme='light']) #sequencerEditor .node {
		background: rgba(255, 255, 255, 0.035);
		border: 1px solid #7d828a41;
		box-shadow:
			0 4px 6px 0px rgba(5, 6, 25, 0.045),
			0 2px 4px -1px rgba(31, 41, 64, 0.025);
	}
	.node:focus,
	.node:focus-visible {
		outline: none !important;
	}
	.node.selected {
		border-color: #3b82f6 !important;
		box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.5);
		z-index: 1000;
	}

	.node-header {
		height: 40px;
		box-sizing: border-box;
		padding: 0 12px;
		display: flex;
		align-items: center;
		background: rgba(255, 255, 255, 0.03);
		border-bottom: 1px solid #7d828a41;
		border-radius: 8px 8px 0 0;
	}

	.node-title {
		font-weight: 600;
		font-size: 0.82rem;
	}

	.node-body {
		padding: 12px;
		display: flex;
		flex-direction: column;
		gap: 8px;
	}

	.ports {
		display: flex;
		flex-direction: column;
		gap: 8px;
	}

	.port-row {
		display: flex;
		align-items: center;
		gap: 8px;
		height: 20px;
	}

	.port-row.input {
		justify-content: flex-start;
	}

	.port-row.output {
		justify-content: flex-end;
	}

	.port-label {
		font-size: 0.8rem;
		color: #94a3b8;
	}

	.port-handle {
		width: 10px;
		height: 10px;
		border-radius: 50%;
		background: #475569;
		border: 2px solid #94a3b8;
		cursor: crosshair;
		transition:
			transform 0.1s,
			background 0.1s,
			box-shadow 0.1s;
	}

	.port-handle:hover,
	.port-handle.highlight {
		transform: scale(1.2);
		background: #3b82f6;
		border-color: white;
		box-shadow: 0 0 0 4px rgba(59, 130, 246, 0.3);
	}

	/* --- Selection Box --- */
	.selection-box {
		position: absolute;
		border: 1px solid rgba(59, 130, 246, 0.8);
		background: rgba(59, 130, 246, 0.1);
		pointer-events: none;
		z-index: 100;
	}
</style>
