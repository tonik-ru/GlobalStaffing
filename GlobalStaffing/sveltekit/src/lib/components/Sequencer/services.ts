import { get, writable, type Writable } from 'svelte/store';

// ----------------------------------------------------------------------------
// Enums & Constants
// ----------------------------------------------------------------------------

export enum PortType {
	Input = 'input',
	Output = 'output'
}

export enum DragMode {
	Idle = 'idle',
	Pan = 'pan',
	Node = 'node',
	Connect = 'connect'
}

export const CONSTANTS = {
	GRID_SIZE: 20,
	NODE_WIDTH: 200,
	HEADER_HEIGHT: 40,
	PORT_HEIGHT: 20,
	PORT_GAP: 8,
	SNAP_RADIUS: 50
};

// ----------------------------------------------------------------------------
// Types & Interfaces
// ----------------------------------------------------------------------------

export type XY = { x: number; y: number };

export interface Port {
	id: string;
	label: string;
	dataType?: string;
}

export interface NodeSchema {
	id: string;
	type: string;
	label: string;
	position: XY;
	inputs: Port[];
	outputs: Port[];
	data?: Record<string, any>;
	width?: number;
	height?: number;
}

export interface ConnectionSchema {
	id: string;
	source: string;
	sourceHandle: string;
	target: string;
	targetHandle: string;
}

export interface GraphState {
	nodes: Record<string, NodeSchema>;
	connections: Record<string, ConnectionSchema>;
}

export interface UIState {
	transform: { x: number; y: number; z: number };
	selection: Set<string>;
	dragMode: DragMode;
	dragStart: XY; // Screen coords
	initialTransform: XY;
	activeNodeId: string | null;
	connectionStart: { nodeId: string; portId: string; type: PortType; x: number; y: number } | null;
	connectionCurrent: XY; // World coords
	closestPort: { nodeId: string; portId: string; type: PortType; x: number; y: number } | null;
}

// ----------------------------------------------------------------------------
// Stores
// ----------------------------------------------------------------------------

export class EditorStore {
	subscribe: Writable<GraphState>['subscribe'];
	set: Writable<GraphState>['set'];
	update: Writable<GraphState>['update'];

	constructor() {
		const store = writable<GraphState>({
			nodes: {},
			connections: {}
		});
		this.subscribe = store.subscribe;
		this.set = store.set;
		this.update = store.update;
	}

	addNode = (node: NodeSchema) => {
		this.update((s) => ({ ...s, nodes: { ...s.nodes, [node.id]: node } }));
	};

	updateNode = (id: string, patch: Partial<NodeSchema>) => {
		this.update((s) => {
			if (!s.nodes[id]) return s;
			return { ...s, nodes: { ...s.nodes, [id]: { ...s.nodes[id], ...patch } } };
		});
	};

	removeNode = (id: string) => {
		this.update((s) => {
			const { [id]: _, ...remainingNodes } = s.nodes;
			const remainingConnections = Object.fromEntries(Object.entries(s.connections).filter(([_, c]) => c.source !== id && c.target !== id));
			return { ...s, nodes: remainingNodes, connections: remainingConnections };
		});
	};

	addConnection = (conn: ConnectionSchema) => {
		this.update((s) => {
			const exists = Object.values(s.connections).some((c) => c.source === conn.source && c.sourceHandle === conn.sourceHandle && c.target === conn.target && c.targetHandle === conn.targetHandle);
			if (exists) return s;
			return { ...s, connections: { ...s.connections, [conn.id]: conn } };
		});
	};

	removeConnection = (id: string) => {
		this.update((s) => {
			const { [id]: _, ...rest } = s.connections;
			return { ...s, connections: rest };
		});
	};
}

export class InteractionStore {
	subscribe: Writable<UIState>['subscribe'];
	set: Writable<UIState>['set'];
	update: Writable<UIState>['update'];

	constructor() {
		const store = writable<UIState>({
			transform: { x: 0, y: 0, z: 1 },
			selection: new Set(),
			dragMode: DragMode.Idle,
			dragStart: { x: 0, y: 0 },
			initialTransform: { x: 0, y: 0 },
			activeNodeId: null,
			connectionStart: null,
			connectionCurrent: { x: 0, y: 0 },
			closestPort: null
		});
		this.subscribe = store.subscribe;
		this.set = store.set;
		this.update = store.update;
	}

	setTransform = (transform: { x: number; y: number; z: number }) => {
		this.update((s) => ({ ...s, transform }));
	};

	select = (id: string, multi = false) => {
		this.update((s) => {
			const newSelection = multi ? new Set(s.selection) : new Set<string>();
			if (s.selection.has(id) && multi) newSelection.delete(id);
			else newSelection.add(id);
			return { ...s, selection: newSelection };
		});
	};

	clearSelection = () => {
		this.update((s) => ({ ...s, selection: new Set() }));
	};

	resetDrag = () => {
		this.update((s) => ({
			...s,
			dragMode: DragMode.Idle,
			activeNodeId: null,
			connectionStart: null,
			closestPort: null
		}));
	};
}

// ----------------------------------------------------------------------------
// Logic Controller
// ----------------------------------------------------------------------------

export class SequencerController {
	canvas: HTMLElement | null = null;
	private store: EditorStore;
	private ui: InteractionStore;

	constructor(store: EditorStore, ui: InteractionStore) {
		this.store = store;
		this.ui = ui;
	}

	mount(canvas: HTMLElement) {
		this.canvas = canvas;
	}

	// --- Helpers ---

	uuid = () => (typeof crypto !== 'undefined' && crypto.randomUUID ? crypto.randomUUID() : Math.random().toString(36).slice(2));

	toWorld = (screenX: number, screenY: number): XY => {
		if (!this.canvas) return { x: 0, y: 0 };
		const rect = this.canvas.getBoundingClientRect();
		const { transform } = get(this.ui);
		return {
			x: (screenX - rect.left - transform.x) / transform.z,
			y: (screenY - rect.top - transform.y) / transform.z
		};
	};

	getPortPosition = (nodeId: string, portId: string, type: PortType): XY => {
		const { nodes } = get(this.store);
		const node = nodes[nodeId];
		if (!node) return { x: 0, y: 0 };

		const list = type === PortType.Input ? node.inputs : node.outputs;
		const portIndex = list.findIndex((p) => p.id === portId);
		if (portIndex === -1) return node.position;

		const bodyStartY = CONSTANTS.HEADER_HEIGHT;
		const padding = 12;
		const rowHeight = CONSTANTS.PORT_HEIGHT;
		const gap = CONSTANTS.PORT_GAP;

		const relativeY = bodyStartY + padding + portIndex * (rowHeight + gap) + rowHeight / 2;
		const xOffset = 17; // Handle radius + padding
		const x = type === PortType.Input ? node.position.x + xOffset : node.position.x + (node.width || CONSTANTS.NODE_WIDTH) - xOffset;
		const y = node.position.y + relativeY;

		return { x, y };
	};

	getBezierPath = (x1: number, y1: number, x2: number, y2: number) => {
		const dist = Math.sqrt(Math.pow(x2 - x1, 2) + Math.pow(y2 - y1, 2));
		const controlOffset = Math.min(dist * 0.5, 150);
		return `M ${x1} ${y1} C ${x1 + controlOffset} ${y1}, ${x2 - controlOffset} ${y2}, ${x2} ${y2}`;
	};

	// --- Event Handlers ---

	onWheel = (e: WheelEvent) => {
		e.preventDefault();
		const { transform } = get(this.ui);

		if (e.ctrlKey || e.metaKey) {
			const zoomSpeed = -0.001;
			const newZoom = Math.max(0.2, Math.min(3, transform.z + e.deltaY * zoomSpeed));

			if (!this.canvas) return;
			const rect = this.canvas.getBoundingClientRect();
			const offsetX = e.clientX - rect.left;
			const offsetY = e.clientY - rect.top;

			const worldBefore = this.toWorld(e.clientX, e.clientY);
			const newX = offsetX - worldBefore.x * newZoom;
			const newY = offsetY - worldBefore.y * newZoom;

			this.ui.setTransform({ x: newX, y: newY, z: newZoom });
		} else {
			this.ui.setTransform({
				...transform,
				x: transform.x - e.deltaX,
				y: transform.y - e.deltaY
			});
		}
	};

	onPointerDown = (e: PointerEvent) => {
		if (e.button === 1 || e.button === 2 || (e.button === 0 && e.altKey)) {
			const { transform } = get(this.ui);
			this.ui.update((s) => ({
				...s,
				dragMode: DragMode.Pan,
				dragStart: { x: e.clientX, y: e.clientY },
				initialTransform: { x: transform.x, y: transform.y }
			}));
			this.canvas?.setPointerCapture(e.pointerId);
		}
	};

	onNodePointerDown = (e: PointerEvent, nodeId: string) => {
		if (e.button !== 0) return;
		e.stopPropagation();
		this.ui.select(nodeId);
		this.ui.update((s) => ({
			...s,
			dragMode: DragMode.Node,
			activeNodeId: nodeId,
			dragStart: { x: e.clientX, y: e.clientY }
		}));
		this.canvas?.setPointerCapture(e.pointerId);
	};

	onPortPointerDown = (e: PointerEvent, nodeId: string, portId: string, type: PortType) => {
		e.stopPropagation();
		if (e.button !== 0) return;

		const rect = (e.currentTarget as HTMLElement).getBoundingClientRect();
		const center = { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 };
		const worldStart = this.toWorld(center.x, center.y);

		this.ui.update((s) => ({
			...s,
			dragMode: DragMode.Connect,
			connectionStart: { nodeId, portId, type, x: worldStart.x, y: worldStart.y },
			connectionCurrent: this.toWorld(e.clientX, e.clientY)
		}));
		this.canvas?.setPointerCapture(e.pointerId);
	};

	onPointerMove = (e: PointerEvent) => {
		const uiState = get(this.ui);
		if (uiState.dragMode === DragMode.Idle) return;

		if (uiState.dragMode === DragMode.Pan) {
			const dx = e.clientX - uiState.dragStart.x;
			const dy = e.clientY - uiState.dragStart.y;
			this.ui.setTransform({
				...uiState.transform,
				x: uiState.initialTransform.x + dx,
				y: uiState.initialTransform.y + dy
			});
		} else if (uiState.dragMode === DragMode.Node && uiState.activeNodeId) {
			const { nodes } = get(this.store);
			const node = nodes[uiState.activeNodeId];
			if (!node) return;

			const s = uiState.transform.z;
			const dx = (e.clientX - uiState.dragStart.x) / s;
			const dy = (e.clientY - uiState.dragStart.y) / s;

			this.store.updateNode(uiState.activeNodeId, {
				position: { x: node.position.x + dx, y: node.position.y + dy }
			});
			this.ui.update((state) => ({ ...state, dragStart: { x: e.clientX, y: e.clientY } }));
		} else if (uiState.dragMode === DragMode.Connect) {
			const mousePos = this.toWorld(e.clientX, e.clientY);

			// Snapping Logic
			let closestPort = null;
			let minInfo = { dist: Infinity, port: null as any };
			const start = uiState.connectionStart;

			if (start) {
				const { nodes } = get(this.store);
				Object.values(nodes).forEach((node) => {
					if (node.id === start.nodeId) return; // Skip self

					// Identify candidates
					const isInput = start.type === PortType.Input;
					const candidates = isInput ? node.outputs : node.inputs;
					const targetType = isInput ? PortType.Output : PortType.Input;

					candidates.forEach((port) => {
						const pos = this.getPortPosition(node.id, port.id, targetType);
						const dist = Math.sqrt(Math.pow(pos.x - mousePos.x, 2) + Math.pow(pos.y - mousePos.y, 2));

						if (dist < CONSTANTS.SNAP_RADIUS && dist < minInfo.dist) {
							minInfo = { dist, port: { nodeId: node.id, portId: port.id, type: targetType, ...pos } };
						}
					});
				});
			}

			if (minInfo.port) {
				closestPort = minInfo.port;
				this.ui.update((state) => ({ ...state, connectionCurrent: { x: minInfo.port.x, y: minInfo.port.y }, closestPort }));
			} else {
				this.ui.update((state) => ({ ...state, connectionCurrent: mousePos, closestPort: null }));
			}
		}
	};

	onPointerUp = (e: PointerEvent) => {
		const uiState = get(this.ui);
		if (uiState.dragMode === DragMode.Connect) {
			const { closestPort, connectionStart } = uiState;

			// If we have a snapped port
			if (closestPort && connectionStart) {
				this.store.addConnection({
					id: this.uuid(),
					source: connectionStart.type === PortType.Output ? connectionStart.nodeId : closestPort.nodeId,
					sourceHandle: connectionStart.type === PortType.Output ? connectionStart.portId : closestPort.portId,
					target: connectionStart.type === PortType.Input ? connectionStart.nodeId : closestPort.nodeId,
					targetHandle: connectionStart.type === PortType.Input ? connectionStart.portId : closestPort.portId
				});
			} else if (connectionStart) {
				// Fallback: Check elementFromPoint (legacy/precise drop)
				// We need to release capture to find element below
				// But we are in pointerUp, capture is usually released or we can release it manually
				// However, since we have snapping, maybe we don't strictly need this fall back if snapping is good?
				// User asked for "easy UX", snapping handles it.
				// I will keep only snapping for now as it's cleaner, unless user specifically asks for pixel-perfect non-snapped.
			}
		}

		this.ui.resetDrag();
		this.canvas?.releasePointerCapture(e.pointerId);
	};
}

// ----------------------------------------------------------------------------
// Exports
// ----------------------------------------------------------------------------

export const sequencer = new EditorStore();
export const ui = new InteractionStore();
export const controller = new SequencerController(sequencer, ui);

// Add default nodes
sequencer.addNode({
	id: 'start',
	type: 'trigger',
	label: 'Start Trigger',
	position: { x: 100, y: 100 },
	inputs: [],
	outputs: [{ id: 'out', label: 'Flow' }]
});

sequencer.addNode({
	id: 'action-1',
	type: 'action',
	label: 'Send Email',
	position: { x: 400, y: 150 },
	inputs: [{ id: 'in', label: 'In' }],
	outputs: [
		{ id: 'out', label: 'Next' },
		{ id: 'err', label: 'Error' }
	]
});
