import type { LayoutLoad } from './$types';

export const load = (async () => {
    return {
        tabs: [
            { name: 'Recipients', route: '/addressbook', routeName: 'addressbook', title: "Address Book", visibility: true },
            { name: 'Customers', route: '/addressbook/customers', routeName: 'customers', title: "Customers", visibility: true },
        ]
    } satisfies Route.Data;
}) satisfies LayoutLoad;