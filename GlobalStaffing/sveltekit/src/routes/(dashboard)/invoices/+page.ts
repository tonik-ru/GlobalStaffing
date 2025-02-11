import type { PageLoad } from './$types';
import { Invoices } from '$lib/components/Invoices/services';

export const load = (async ({ url, parent }) => {
	await parent();
	const invoices = new Invoices();
	return {
		wide: false,
		title: 'Invoices',
		autoScale: true,
		action: [
			{
				text: 'New Invoice',
				callback: () => {
					invoices.loadInvoice();
				}
			}
		]
	};
}) satisfies PageLoad;

//<Button text="New Request" size="lg" className="btn-glow btn-w2" icon="add-plus" onClick={() => invoices.loadInvoice()} />
