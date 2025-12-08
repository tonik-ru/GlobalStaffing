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
	Connect = 'connect',
	Select = 'select'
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
	// Selection Box
	selectionBox: { x: number; y: number; w: number; h: number } | null = null;
	// Modal State
	openNodeModal: boolean = false;
}
// Explicitly export the store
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

	keys = new Set<string>();

	onKeyDown = (e: KeyboardEvent) => this.keys.add(e.code);
	onKeyUp = (e: KeyboardEvent) => this.keys.delete(e.code);

	mount = (canvas: HTMLElement) => {
		this.canvas = canvas;
		window.addEventListener('keydown', this.onKeyDown);
		window.addEventListener('keyup', this.onKeyUp);
		this.init();
	};

	destroy = () => {
		window.removeEventListener('keydown', this.onKeyDown);
		window.removeEventListener('keyup', this.onKeyUp);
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
		this.dragInitialPositions = {};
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

		let yOffset = bodyStartY + padding;

		if (type === ePortType.Output && node.inputs && node.inputs.length > 0) {
			yOffset += node.inputs.length * (rowHeight + gap);
		}

		const relativeY = yOffset + portIndex * (rowHeight + gap) + rowHeight / 2;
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
	};

	onPointerDown = async (e: PointerEvent) => {
		const { transform } = get(SequencerCanvasStore);

		// Space + Click (Space key check is usually on keyboard event, but PointerEvent inherits UIEvent/Event? No, but MouseEvent does)
		// Actually PointerEvent inherits MouseEvent. But holding space requires tracking key state or checking e.getModifierState?
		// e.button === 1 is Middle Click
		// For Space + Click we usually track space key separately or check modifier if it was Ctrl/Alt/Shift. Space isn't a modifier in that sense.
		// We'll stick to Middle click or Alt+Click for Pan as requested originally, OR check active keys if we tracked them.
		// User asked: "holding down SPACE key + click+drag on canvas will pan"

		// Correct way to check keys during mouse event without global listener
		// Unfortunately 'Space' isn't in getModifierState.
		// We'll assume global keyboard tracking or just use Alt for now as fallback,
		// OR we can add a window 'keydown' listener to toggle a 'spacePressed' state in store.

		// Let's stick to just Middle Click or Alt for now to fix the lint error first,
		// and we can add proper Space support via window listener later if strictly needed.
		// Wait, user explicitly asked for SPACE.
		// I will use a simple keyboard tracker in the service.

		if (e.button === 1 || (e.button === 0 && this.keys.has('Space'))) {
			await SequencerCanvasStoreUpdate({
				dragMode: eDragMode.Pan,
				dragStart: { x: e.clientX, y: e.clientY },
				initialTransform: { x: transform.x, y: transform.y }
			});
			this.canvas?.setPointerCapture(e.pointerId);
			return;
		}

		// Left Click on Canvas -> Selection Box
		if (e.button === 0) {
			await this.clearSelection();
			const worldPos = this.toWorld(e.clientX, e.clientY);
			await SequencerCanvasStoreUpdate({
				dragMode: eDragMode.Select,
				dragStart: { x: e.clientX, y: e.clientY }, // Screen coords for delta
				selectionBox: { x: worldPos.x, y: worldPos.y, w: 0, h: 0 }
			});
			this.canvas?.setPointerCapture(e.pointerId);
		}
	};

	lastClickTime = 0;
	lastClickNodeId: string | null = null;
	dragInitialPositions: Record<string, XY> = {};

	onNodePointerDown = async (e: PointerEvent, nodeId: string) => {
		const isSpacePressed = this.keys.has('Space');
		if (e.button !== 0 || isSpacePressed) return;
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

		// Selection Logic
		const { selection } = get(SequencerCanvasStore);
		const isMulti = e.ctrlKey || e.shiftKey || e.metaKey;

		if (!isSpacePressed) {
			if (isMulti) {
				// Toggle if modifier held
				await this.select(nodeId, true);
			} else {
				// If not modifier, only select if not already selected (preserves group selection for drag)
				if (!selection.has(nodeId)) {
					await this.select(nodeId, false);
				}
			}
		}

		// Capture initial positions for drag
		const currentStore = get(SequencerStore);
		const currentCanvas = get(SequencerCanvasStore); // Get fresh selection
		this.dragInitialPositions = {};

		if (currentCanvas.selection.size > 0) {
			currentCanvas.selection.forEach((id) => {
				const node = currentStore.nodes?.[id];
				if (node) this.dragInitialPositions[id] = { ...node.position };
			});
		} else {
			// Fallback if selection somehow empty but we clicked a node
			const node = currentStore.nodes?.[nodeId];
			if (node) this.dragInitialPositions[nodeId] = { ...node.position };
		}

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
		const isSpacePressed = this.keys.has('Space');
		if (uiState.dragMode === eDragMode.Idle) return;

		if (uiState.dragMode === eDragMode.Pan) {
			const dx = e.clientX - uiState.dragStart.x;
			const dy = e.clientY - uiState.dragStart.y;
			await this.setTransform({
				...uiState.transform,
				x: uiState.initialTransform.x + dx,
				y: uiState.initialTransform.y + dy
			});
		} else if (uiState.dragMode === eDragMode.Select && uiState.selectionBox && !isSpacePressed) {
			const worldPos = this.toWorld(e.clientX, e.clientY);
			const startX = uiState.selectionBox.x;
			const startY = uiState.selectionBox.y;

			await SequencerCanvasStoreUpdate({
				selectionBox: {
					x: startX,
					y: startY,
					w: worldPos.x - startX,
					h: worldPos.y - startY
				}
			});
		} else if (uiState.dragMode === eDragMode.Node && uiState.activeNodeId && !isSpacePressed) {
			const s = uiState.transform.z;
			// Total Delta from drag start (robust against async state updates)
			const dx = (e.clientX - uiState.dragStart.x) / s;
			const dy = (e.clientY - uiState.dragStart.y) / s;

			const _store = get(SequencerStore);
			const _newNodes = { ..._store.nodes };
			let modified = false;

			for (const [id, initialPos] of Object.entries(this.dragInitialPositions)) {
				if (_newNodes[id]) {
					_newNodes[id] = {
						..._newNodes[id],
						position: { x: initialPos.x + dx, y: initialPos.y + dy }
					};
					modified = true;
				}
			}

			if (modified) {
				await SequencerStoreUpdate({ ..._store, nodes: _newNodes }, { replace: true });
			}
			// Note: We do NOT update dragStart here, as we calculate total delta from initial drag start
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
		} else if (uiState.dragMode === eDragMode.Select && uiState.selectionBox) {
			// Calculate selection
			const box = uiState.selectionBox;
			const x = box.w > 0 ? box.x : box.x + box.w;
			const y = box.h > 0 ? box.y : box.y + box.h;
			const w = Math.abs(box.w);
			const h = Math.abs(box.h);

			const { nodes } = get(SequencerStore);
			const selectedIds = new Set<string>();

			Object.values(nodes || {}).forEach((node) => {
				const nodeW = node.width || this.DATA.NODE_WIDTH;
				const nodeH = node.height || 100; // approx

				if (node.position.x < x + w && node.position.x + nodeW > x && node.position.y < y + h && node.position.y + nodeH > y) {
					selectedIds.add(node.id);
				}
			});

			await SequencerCanvasStoreUpdate({ selection: selectedIds, selectionBox: null });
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
