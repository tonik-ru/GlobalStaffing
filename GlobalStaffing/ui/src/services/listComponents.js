class Components {
	async Get(componentName = '') {
		let LoadComponent;
		switch (componentName) {
			// List of all callable components from outside svelte app
			// !! ONLY INCLUDE COMPONENTS THAT ARE CALLED FROM OUTSIDE SVELTE APP !!
			// When new component is created, please add it as a case here
			// case name ie "GiftCards" is extract from ID that calls it from outside svelte app
			// example <div id="bbaSvelte-GiftCards"></div> splits ID "bbaSvelte-" "GiftCards" and takes second part as case
			case 'BBA':
				LoadComponent = (await import('../components/BBA.svelte')).default;
				break;
			case 'Header':
				LoadComponent = (await import('../components/Header/Header.svelte')).default;
				break;
			case 'Dashboard':
				LoadComponent = (await import('../components/Dashboard/Dashboard.svelte')).default;
				break;
			case 'Activity':
				LoadComponent = (await import('../components/Dashboard/Activity.svelte')).default;
				break;
			case 'Helpdesk':
				LoadComponent = (await import('../components/Helpdesk/Helpdesk.svelte')).default;
				break;
			case 'DevDocs':
				LoadComponent = (await import('../components/DevDocs.svelte')).default;
				break;
			case 'Approvals':
				LoadComponent = (await import('../components/Settings/Approvals.svelte')).default;
				break;
			case 'Settings':
				LoadComponent = (await import('../components/Settings/Settings.svelte')).default;
				break;
			case 'Invoices':
				LoadComponent = (await import('../components/Invoices/Invoices.svelte')).default;
				break;
			case 'Login':
				LoadComponent = (await import('../components/Login/Login.svelte')).default;
				break;
			case 'ViewInvoice':
				LoadComponent = (await import('../components/Invoices/ViewInvoice.svelte')).default;
				break;
			case 'MinersDashboard':
				LoadComponent = (await import('../components/NFT/MinersDashboard/Workers.svelte')).default;
				break;
			case 'WattumDashboard':
				LoadComponent = (await import('../components/NFT/MinersDashboard/WattumDashboard.svelte')).default;
				break;
			case 'Reports':
				LoadComponent = (await import('../components/Reports/Reports.svelte')).default;
				break;
			case 'Transactions':
				LoadComponent = (await import('../components/Transactions/Transactions.svelte')).default;
				break;
			case 'UITester':
				LoadComponent = (await import('../components/UITester.svelte')).default;
				break;
			case 'Recipient':
				LoadComponent = (await import('../components/AddressBook/AddressBook.svelte')).default;
				break;
			// case 'AddressBook':
				// LoadComponent = (await import('../components/AddressBook/Customers.svelte')).default;
				// break;
			// End Components List
		}

		let loadedComponent = { load: LoadComponent, name: componentName };
		return await loadedComponent;
	}
}

export default new Components();
