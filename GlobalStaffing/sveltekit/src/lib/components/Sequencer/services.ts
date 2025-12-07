import { get, writable } from 'svelte/store';
import { storeUpdate } from '$services/utilities/stores';

// ----------------------------------------------------------------------------
// Enums & Constants
// ----------------------------------------------------------------------------

export enum ePortType {
	Input = 'input',
	Output = 'output'
}

export enum eDragMode {
	Idle = 'idle',
	Pan = 'pan',
	Node = 'node',
	Connect = 'connect'
}

// ----------------------------------------------------------------------------
// Data Structures
// ----------------------------------------------------------------------------

export type XY = { x: number; y: number };

export interface iPort {
	id: string;
	label: string;
	dataType?: string;
}

export interface iNodeSchema {
	id: string;
	type: string;
	label: string;
	position: XY;
	inputs: iPort[];
	outputs: iPort[];
	data?: Record<string, any>;
	width?: number;
	height?: number;
}

export interface iConnectionSchema {
	id: string;
	source: string;
	sourceHandle: string;
	target: string;
	targetHandle: string;
}

// ----------------------------------------------------------------------------
// Static Data
// ----------------------------------------------------------------------------

export class SequencerData {
	GRID_SIZE = 20;
	NODE_WIDTH = 200;
	HEADER_HEIGHT = 40;
	PORT_HEIGHT = 20;
	PORT_GAP = 8;
	SNAP_RADIUS = 50;
}

// ----------------------------------------------------------------------------
// Stores (State)
// ----------------------------------------------------------------------------

export class SequencerState {
	nodes: Record<string, iNodeSchema> = {};
	connections: Record<string, iConnectionSchema> = {};
}
export const SequencerStore = writable<SequencerState>(new SequencerState());
export const SequencerStoreUpdate = async (state: Partial<SequencerState>, suConfig = { replace: false }): Promise<SequencerState> => {
	await storeUpdate(SequencerStore, state, suConfig);
	return get(SequencerStore) as SequencerState;
};

export class SequencerCanvasState {
	transform: { x: number; y: number; z: number } = { x: 0, y: 0, z: 1 };
	selection: Set<string> = new Set();
	dragMode: eDragMode = eDragMode.Idle;
	dragStart: XY = { x: 0, y: 0 }; // Screen coords
	initialTransform: XY = { x: 0, y: 0 };
	activeNodeId: string | null = null;
	connectionStart: { nodeId: string; portId: string; type: ePortType; x: number; y: number } | null = null;
	connectionCurrent: XY = { x: 0, y: 0 }; // World coords
	closestPort: { nodeId: string; portId: string; type: ePortType; x: number; y: number } | null = null;
	// Modal State
	openNodeModal: boolean = false;
}
export const SequencerCanvasStore = writable<SequencerCanvasState>(new SequencerCanvasState());
export const SequencerCanvasStoreUpdate = async (state: Partial<SequencerCanvasState>, suConfig = { replace: false }): Promise<SequencerCanvasState> => {
	await storeUpdate(SequencerCanvasStore, state, suConfig);
	return get(SequencerCanvasStore) as SequencerCanvasState;
};

export class SequencerUIState {
	openNodeModal: boolean = false;
}
export const SequencerUIStore = writable<SequencerUIState>(new SequencerUIState());
export const SequencerUIStoreUpdate = async (state: Partial<SequencerUIState>, suConfig = { replace: false }): Promise<SequencerUIState> => {
	await storeUpdate(SequencerUIStore, state, suConfig);
	return get(SequencerUIStore) as SequencerUIState;
};

// ----------------------------------------------------------------------------
// Services (Business Logic)
// ----------------------------------------------------------------------------

export class SequencerService {
	DATA = new SequencerData();
	canvas: HTMLElement | null = null;

	mount = (canvas: HTMLElement) => {
		this.canvas = canvas;
		this.init();
	};

	init = async () => {
		// Example Initial Data
		await this.addNode({
			id: 'start',
			type: 'trigger',
			label: 'Start Trigger',
			position: { x: 100, y: 100 },
			inputs: [],
			outputs: [{ id: 'out', label: 'Flow' }]
		});

		await this.addNode({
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
	};

	// --- Graph Management ---

	addNode = async (node: iNodeSchema) => {
		const _store = get(SequencerStore);
		if (!_store.nodes) _store.nodes = {};
		_store.nodes[node.id] = node;
		await SequencerStoreUpdate(_store, { replace: true });
	};

	updateNode = async (id: string, patch: Partial<iNodeSchema>) => {
		const _store = get(SequencerStore);
		if (!_store.nodes || !_store.nodes[id]) return;
		_store.nodes[id] = { ..._store.nodes[id], ...patch };
		await SequencerStoreUpdate(_store, { replace: true });
	};

	removeNode = async (id: string) => {
		const _store = get(SequencerStore);
		if (_store.nodes) delete _store.nodes[id];
		// Clean up connections
		if (_store.connections) {
			for (const key in _store.connections) {
				const c = _store.connections[key];
				if (c.source === id || c.target === id) {
					delete _store.connections[key];
				}
			}
		}
		await SequencerStoreUpdate(_store, { replace: true });
	};

	addConnection = async (conn: iConnectionSchema) => {
		const _store = get(SequencerStore);
		// Duplicate check
		const exists = Object.values(_store.connections || {}).some(
			(c) => c.source === conn.source && c.sourceHandle === conn.sourceHandle && c.target === conn.target && c.targetHandle === conn.targetHandle
		);
		if (exists) return;
		if (!_store.connections) _store.connections = {};
		_store.connections[conn.id] = conn;
		await SequencerStoreUpdate(_store, { replace: true });
	};

	// --- UI Logic ---

	setTransform = async (transform: { x: number; y: number; z: number }) => {
		await SequencerCanvasStoreUpdate({ transform });
	};

	select = async (id: string, multi = false) => {
		const _canvas = get(SequencerCanvasStore);
		const newSelection = multi ? new Set(_canvas.selection) : new Set<string>();
		if (_canvas.selection.has(id) && multi) newSelection.delete(id);
		else newSelection.add(id);
		await SequencerCanvasStoreUpdate({ selection: newSelection });
	};

	clearSelection = async () => {
		await SequencerCanvasStoreUpdate({ selection: new Set() });
	};

	resetDrag = async () => {
		await SequencerCanvasStoreUpdate({
			dragMode: eDragMode.Idle,
			activeNodeId: null,
			connectionStart: null,
			closestPort: null
		});
	};

	// --- Helpers ---

	uuid = () => (typeof crypto !== 'undefined' && crypto.randomUUID ? crypto.randomUUID() : Math.random().toString(36).slice(2));

	toWorld = (screenX: number, screenY: number): XY => {
		if (!this.canvas) return { x: 0, y: 0 };
		const rect = this.canvas.getBoundingClientRect();
		const { transform } = get(SequencerCanvasStore);
		return {
			x: (screenX - rect.left - transform.x) / transform.z,
			y: (screenY - rect.top - transform.y) / transform.z
		};
	};

	getPortPosition = (nodeId: string, portId: string, type: ePortType): XY => {
		const { nodes } = get(SequencerStore);
		const node = nodes?.[nodeId];
		if (!node) return { x: 0, y: 0 };

		const list = type === ePortType.Input ? node.inputs : node.outputs;
		const portIndex = list.findIndex((p) => p.id === portId);
		if (portIndex === -1) return node.position;

		const bodyStartY = this.DATA.HEADER_HEIGHT;
		const padding = 12;
		const rowHeight = this.DATA.PORT_HEIGHT;
		const gap = this.DATA.PORT_GAP;

		const relativeY = bodyStartY + padding + portIndex * (rowHeight + gap) + rowHeight / 2;
		const xOffset = 17; // Handle radius + padding
		const x = type === ePortType.Input ? node.position.x + xOffset : node.position.x + (node.width || this.DATA.NODE_WIDTH) - xOffset;
		const y = node.position.y + relativeY;

		return { x, y };
	};

	getBezierPath = (x1: number, y1: number, x2: number, y2: number) => {
		const dist = Math.sqrt(Math.pow(x2 - x1, 2) + Math.pow(y2 - y1, 2));
		const controlOffset = Math.min(dist * 0.5, 150);
		return `M ${x1} ${y1} C ${x1 + controlOffset} ${y1}, ${x2 - controlOffset} ${y2}, ${x2} ${y2}`;
	};

	// --- Event Handlers ---

	onWheel = async (e: WheelEvent) => {
		e.preventDefault();
		const { transform } = get(SequencerCanvasStore);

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

			await this.setTransform({ x: newX, y: newY, z: newZoom });
		} else {
			await this.setTransform({
				...transform,
				x: transform.x - e.deltaX,
				y: transform.y - e.deltaY
			});
		}
	};

	onPointerDown = async (e: PointerEvent) => {
		if (e.button === 1 || e.button === 2 || (e.button === 0 && e.altKey)) {
			const { transform } = get(SequencerCanvasStore);
			await SequencerCanvasStoreUpdate({
				dragMode: eDragMode.Pan,
				dragStart: { x: e.clientX, y: e.clientY },
				initialTransform: { x: transform.x, y: transform.y }
			});
			this.canvas?.setPointerCapture(e.pointerId);
		}
	};

	lastClickTime = 0;
	lastClickNodeId: string | null = null;

	onNodePointerDown = async (e: PointerEvent, nodeId: string) => {
		if (e.button !== 0) return;
		e.stopPropagation();

		// Manual Double Click Detection
		const now = Date.now();
		const isDoubleClick = this.lastClickNodeId === nodeId && now - this.lastClickTime < 300;
		this.lastClickTime = now;
		this.lastClickNodeId = nodeId;

		if (isDoubleClick) {
			await this.onNodeDoubleClick(e, nodeId);
			return;
		}

		await this.select(nodeId);
		await SequencerCanvasStoreUpdate({
			dragMode: eDragMode.Node,
			activeNodeId: nodeId,
			dragStart: { x: e.clientX, y: e.clientY }
		});
		this.canvas?.setPointerCapture(e.pointerId);
	};

	onNodeDoubleClick = async (e: MouseEvent, nodeId: string) => {
		e.stopPropagation();
		await this.openNodeModal(nodeId);
	};

	onPortPointerDown = async (e: PointerEvent, nodeId: string, portId: string, type: ePortType) => {
		e.stopPropagation();
		if (e.button !== 0) return;

		const rect = (e.currentTarget as HTMLElement).getBoundingClientRect();
		const center = { x: rect.left + rect.width / 2, y: rect.top + rect.height / 2 };
		const worldStart = this.toWorld(center.x, center.y);

		await SequencerCanvasStoreUpdate({
			dragMode: eDragMode.Connect,
			connectionStart: { nodeId, portId, type, x: worldStart.x, y: worldStart.y },
			connectionCurrent: this.toWorld(e.clientX, e.clientY)
		});
		this.canvas?.setPointerCapture(e.pointerId);
	};

	onPointerMove = async (e: PointerEvent) => {
		const uiState = get(SequencerCanvasStore);
		if (uiState.dragMode === eDragMode.Idle) return;

		if (uiState.dragMode === eDragMode.Pan) {
			const dx = e.clientX - uiState.dragStart.x;
			const dy = e.clientY - uiState.dragStart.y;
			await this.setTransform({
				...uiState.transform,
				x: uiState.initialTransform.x + dx,
				y: uiState.initialTransform.y + dy
			});
		} else if (uiState.dragMode === eDragMode.Node && uiState.activeNodeId) {
			const { nodes } = get(SequencerStore);
			const node = nodes[uiState.activeNodeId];
			if (!node) return;

			const s = uiState.transform.z;
			const dx = (e.clientX - uiState.dragStart.x) / s;
			const dy = (e.clientY - uiState.dragStart.y) / s;

			await this.updateNode(uiState.activeNodeId, {
				position: { x: node.position.x + dx, y: node.position.y + dy }
			});
			await SequencerCanvasStoreUpdate({ dragStart: { x: e.clientX, y: e.clientY } });
		} else if (uiState.dragMode === eDragMode.Connect) {
			const mousePos = this.toWorld(e.clientX, e.clientY);

			// Snapping Logic
			let closestPort = null;
			let minInfo = { dist: Infinity, port: null as any };
			const start = uiState.connectionStart;

			if (start) {
				const { nodes } = get(SequencerStore);
				Object.values(nodes).forEach((node) => {
					if (node.id === start.nodeId) return; // Skip self

					// Identify candidates
					const isInput = start.type === ePortType.Input;
					const candidates = isInput ? node.outputs : node.inputs;
					const targetType = isInput ? ePortType.Output : ePortType.Input;

					candidates.forEach((port) => {
						const pos = this.getPortPosition(node.id, port.id, targetType);
						const dist = Math.sqrt(Math.pow(pos.x - mousePos.x, 2) + Math.pow(pos.y - mousePos.y, 2));

						if (dist < this.DATA.SNAP_RADIUS && dist < minInfo.dist) {
							minInfo = { dist, port: { nodeId: node.id, portId: port.id, type: targetType, ...pos } };
						}
					});
				});
			}

			if (minInfo.port) {
				closestPort = minInfo.port;
				await SequencerCanvasStoreUpdate({ connectionCurrent: { x: minInfo.port.x, y: minInfo.port.y }, closestPort });
			} else {
				await SequencerCanvasStoreUpdate({ connectionCurrent: mousePos, closestPort: null });
			}
		}
	};

	onPointerUp = async (e: PointerEvent) => {
		const uiState = get(SequencerCanvasStore);
		if (uiState.dragMode === eDragMode.Connect) {
			const { closestPort, connectionStart } = uiState;

			// If we have a snapped port
			if (closestPort && connectionStart) {
				await this.addConnection({
					id: this.uuid(),
					source: connectionStart.type === ePortType.Output ? connectionStart.nodeId : closestPort.nodeId,
					sourceHandle: connectionStart.type === ePortType.Output ? connectionStart.portId : closestPort.portId,
					target: connectionStart.type === ePortType.Input ? connectionStart.nodeId : closestPort.nodeId,
					targetHandle: connectionStart.type === ePortType.Input ? connectionStart.portId : closestPort.portId
				});
			}
		}

		await this.resetDrag();
		this.canvas?.releasePointerCapture(e.pointerId);
	};

	openNodeModal = async (nodeId: string) => {
		await SequencerUIStoreUpdate({ openNodeModal: true });
	};
	closeNodeModal = async () => {
		await SequencerUIStoreUpdate({ openNodeModal: false });
	};
}
