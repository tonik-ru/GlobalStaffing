import { delegate } from 'tippy.js';
// import 'tippy.js/animations/scale.css';
// import 'tippy.js/themes/light-border.css';
import 'tippy.js/themes/translucent.css';
import 'tippy.js/dist/tippy.css';

delegate('body', {
	// this is parent component, will work all over body
	target: '[data-tip]', // this is child selector
	content: (reference) => {
		return reference.getAttribute('data-tip');
	},
	animation: false,
	theme: 'translucent',
	interactive: false,
	allowHTML: false,
	appendTo: document.body,
	onMount(instance, reference) {
		if (!instance.reference.dataset.tip && !instance.reference.dataset.btip) {
			instance.destroy();
			return;
		}
		instance.setContent(instance.reference.dataset.tip);
		if (instance.props.content == '') {
			instance.hide(); // hide if no text value has in target
		}
		if (instance.reference.dataset.btip) {
			instance.popper.classList.add('tip-hasmore');
		}
	},
});
/* we can have multiple styled and selector */

// delegate('body', {
//     target: '[tippy-tooltip-interact]',
//     content: (reference) => { return reference.getAttribute('tippy-tooltip-interact') },
//     animation: 'scale'
// })
