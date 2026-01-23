import { delegate, followCursor } from 'tippy.js';
import 'tippy.js/themes/translucent.css';
import 'tippy.js/dist/tippy.css';

const referencesSet = new Set();
const hidratePoppers = () => {
	setTimeout(() => {
		const references = Array.from(referencesSet);
		references.forEach((reference) => {
			const [referenceClass, popperID] = reference.split('!!!');
			const referenceElement = referenceClass ? document?.querySelector(`.${referenceClass}`) : null;
			if (!referenceElement && popperID) {
				try {
					const popper = document.querySelector(`#${CSS.escape(popperID)}`);
					if (popper) {
						popper.remove();
					}
				} catch (e) {
					console.warn('Invalid popper ID:', popperID);
				}
			}
		});
	}, 50);
};

// Check if tippy should be disabled
const shouldDisableTippy = () => {
	return document.body.classList.contains('preventTippy');
};

delegate('body', {
	target: '[data-tip]',
	content: (reference) => {
		if (shouldDisableTippy()) return '';
		return reference.getAttribute('data-tip') || '';
	},
	animation: false,
	theme: 'dark',
	interactive: false,
	allowHTML: false,
	appendTo: document.body,
	onCreate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? '';
		const popperID = instance?.popper?.id ?? '';
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onAfterUpdate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? '';
		const popperID = instance?.popper?.id ?? '';
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onMount(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		if (!instance.reference['dataset'].tip && !instance.reference['dataset'].btip) {
			instance.destroy();
			return;
		}
		instance.setContent(instance.reference['dataset'].tip);
		if (instance.props.content == '') {
			instance.hide(); // hide if no text value has in target
		}
		if (instance.reference['dataset'].btip) {
			instance.popper.classList.add('tip-hasmore');
		}
	},
	onHidden(instance) {
		// Check if reference element still exists in DOM
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		// Ensure the tooltip element is removed from DOM
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});
/* we can have multiple styled and selector */

delegate('body', {
	target: '[data-tippy]',
	content: (reference) => {
		if (shouldDisableTippy()) return '';
		return reference.getAttribute('data-tippy') || '';
	},
	animation: false,
	theme: 'dark',
	interactive: false,
	allowHTML: false,
	appendTo: document.body,
	placement: 'top',
	followCursor: 'horizontal',
	plugins: [followCursor],
	popperOptions: {
		modifiers: [
			{
				name: 'arrow',
				options: {
					element: '.tippy-arrow',
					padding: 5
				}
			},
			{
				name: 'computeStyles',
				options: {
					adaptive: false,
					gpuAcceleration: false
				}
			}
		]
	},
	onCreate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? '';
		const popperID = instance?.popper?.id ?? '';
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onAfterUpdate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		const referenceClass = instance?.reference?.classList[instance?.reference?.classList?.length - 1] ?? '';
		const popperID = instance?.popper?.id ?? '';
		if (!referencesSet.has(`${referenceClass}!!!${popperID}`)) {
			referencesSet.add(`${referenceClass}!!!${popperID}`);
		}
		hidratePoppers();
	},
	onMount(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
		if (!instance.reference['dataset'].tippy) {
			instance.destroy();
			return;
		}
		instance.setContent(instance.reference['dataset'].tippy);
		if (instance.props.content == '') {
			instance.hide();
		}
	},
	onHidden(instance) {
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});

delegate('body', {
	target: '[data-tip-html]',
	animation: false,
	theme: 'dark',
	interactive: false,
	allowHTML: true,
	appendTo: document.body,
	placement: 'top',
	followCursor: 'horizontal',
	plugins: [followCursor],
	popperOptions: {
		modifiers: [
			{
				name: 'arrow',
				options: {
					element: '.tippy-arrow',
					padding: 5
				}
			},
			{
				name: 'computeStyles',
				options: {
					adaptive: false,
					gpuAcceleration: false
				}
			}
		]
	},
	content: (reference) => {
		if (shouldDisableTippy()) return '';
		return reference.getAttribute('data-tip-html') || '';
	},
	onCreate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onAfterUpdate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onMount(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onHidden(instance) {
		// Check if reference element still exists in DOM
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		// Ensure the tooltip element is removed from DOM
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});

delegate('body', {
	target: '[data-tip-interact]',
	theme: 'dark',
	interactive: true,
	delay: [0, 200], // Optional: delay hiding to allow mouse movement
	hideOnClick: false, // Optional: prevent
	content: (reference) => {
		if (shouldDisableTippy()) return '';
		return reference.getAttribute('data-tip-interact') || '';
	},
	animation: 'scale',
	onCreate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onAfterUpdate(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onMount(instance) {
		if (shouldDisableTippy()) {
			instance.destroy();
			return;
		}
	},
	onHidden(instance) {
		// Check if reference element still exists in DOM
		if (!document.body.contains(instance.reference)) {
			instance.destroy();
		}
	},
	onDestroy(instance) {
		// Ensure the tooltip element is removed from DOM
		if (instance.popper && instance.popper.parentNode) {
			instance.popper.parentNode.removeChild(instance.popper);
		}
	}
});
