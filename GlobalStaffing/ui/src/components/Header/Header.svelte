<script lang="ts">
	import { sessionSettings } from '../../services/utilities/stores'
	import Data from '../../services/utilities/data';
	import Storage from '../../services/utilities/storage';
	import CompanySwitch from './CompanySwitch.svelte';
	import Hamburger from './Hamburger.svelte';
	import {Label, Device, Button} from '../../services/elements'
	import { fly } from 'svelte/transition';
	import { quintOut } from 'svelte/easing';
	import {device} from '../../services/utilities/general'

	// import { CupertinoPane } from 'cupertino-pane';
	// import { onMount } from 'svelte';

	// let myPane;
	// onMount(()=> {
	// 	myPane = new CupertinoPane('.cupertino-pane', {
	// 		backdrop:true
	// 	});
	// })
	// const showPane = () => {
	// 	console.log(myPane);
		
	// 	myPane.present({animate: true});
	// }

	$: settings = $sessionSettings;
	
	let menus;
	let data = new Data();

	let hamburgerActive = false;

	const headerInit = async () => {
		//settings = await data.get("sessionSettings");
		menus = await data.get("bbMenus");
		if (!menus && settings["isLoggedIn"]) {
			menus = await data.download("sessionSettings", {menu:true}, {storageName:"bbMenus", scope:"headerMenu"});	
		}

		setTimeout(()=> {
			const storage = new Storage();
			const bbHdr = document.getElementById("bbHeader");
			if (bbHdr) {
				const html = bbHdr.outerHTML.toString();
				storage.set("bbHdr",encodeURI(html))
			}
		},10)
	}
	
	headerInit();

	let scrollY = 0;
	let showSubMenu = false;
	let inSubMenu = false;
	let subID;
	let subPositionLeft = 0;
	let subTmr;
	const subMenu = el => {
		el.onmouseover = ()=> {
			clearTimeout(subTmr);
			subID = el.dataset.id;
			subPositionLeft = el.offsetLeft
			showSubMenu = true;
			inSubMenu = false;
		}
		el.onmouseout = event => {
			clearTimeout(subTmr);
			subTmr = setTimeout(()=> {
				showSubMenu = false;
			}, 150)
		}
	}
	const subMenuEnter = el => {
		clearTimeout(subTmr);
		inSubMenu = true;
	}

	const subMenuLeave = el => {
		clearTimeout(subTmr);
		subTmr = setTimeout(()=> {
			inSubMenu = false;
			showSubMenu = false;
		}, 300)
	}

	let thdr = document.getElementById("thdr");
	if(thdr) thdr.remove();

</script>

<!-- <div class="cupertino-pane">
    <h1>Header</h1>
    <div class="content">Content</div>    
</div> -->



<div id="bbHeader" class="container-fluid p0 m0 w100">
	{#if menus && settings && settings["isLoggedIn"]}
	{#if scrollY > 90}
	<div class="hdrPh w100 p-r z1"></div>
	{/if}
	<header class="w100 d-flex align-items-center bg-blur {scrollY < 90 ? "p-r" : "p-f sticky"} {hamburgerActive ? "hamActive" : ""}" >
		<Device type="desktop">
			<div class="flex-1 align-items-center justify-content-start d-flex"><img class="bbLogo" src='/ui/src/contenttheme/{settings["theme"]}/logo-icon.svg' alt="logo" style="margin-left:15px;"></div>
		</Device>
		<div class="container">
			<div class="d-flex justify-content-start gap-2 p-r">
				<Hamburger className="flex-shrink-0 align-self-center" bind:hamburgerActive={hamburgerActive} menus={menus} />
					<Device type="desktop">
						<div class="bbMenu d-flex gap-4 p-r align-items-center">
							<!-- MENUS-->
							<a href="{menus["Dashboard"]}">Dashboard</a>
							<a use:subMenu href="javascript:void(0)" class:active={showSubMenu && subID == "payments"} data-id="payments">Payments</a>
							{#if menus["Recurring Deposits"]}
								<a use:subMenu href="javascript:void(0)" class:active={showSubMenu && subID == "deposit"} data-id="deposit">Deposit</a>
							{:else}
								<a href="{menus["Onetime Deposit"]}">Deposit</a>
							{/if}
							<a href="{menus["Recipients"]}">Recipients</a>
							<a href="{menus["Accounts"]}">Accounts</a>
							<a href="{menus["Gift Cards"]}">Gift Cards</a>
							{#if settings["isMasterUser"]}
								<a use:subMenu href="javascript:void(0)" class:active={showSubMenu && subID == "backoffice"} data-id="backoffice">Backoffice</a>
							{/if}

							<!-- SUB MENUS-->
							{#if showSubMenu}
								<div use:subMenuEnter in:fly={{y:30, duration:300, easing:quintOut}} on:mouseenter={subMenuEnter} on:mouseleave={subMenuLeave} class="bbSubMenu b-r bg-white shadow-menu p20 p-a z5 wfc align-self-start" style="left:{subPositionLeft}px">
									{#if subID == "payments"}
										<a href={menus["Pay Bills"]}>Pay Bills</a>
										<a href={menus["Transfer Funds"]}>Transfer Funds</a>
										<a href={menus["Withdraw To Bank"]}>Withdraw to Bank</a>
										<a href={menus["Send Wire Transfer"]}>Send Wire Transfer</a>
										<a href={menus["Invoices"]}>Invoices</a>
									{/if}
									{#if subID == "deposit"}
										<a href={menus["Onetime Deposit"]}>Onetime Deposit</a>
										<a href={menus["Recurring Deposits"]}>Recurring Deposits</a>
									{/if}
									{#if subID == "backoffice"}
										<div class="row g-5">
											<div class="col-6">
												<Label text="System"/>
												<a href={menus["New Customer"]}>New Customer</a>
												<a href={menus["Compliance"]}>Compliance</a>
												<a href={menus["Reserves"]}>Reserves</a>
												<a href={menus["Exchanges"]}>Exchanges</a>
												<a href={menus["Blocked IPs"]}>Blocked IPs</a>
												<a href={menus["Reports"]}>Reports</a>
											</div>
											<div class="col-6">
												<Label text="Operation"/>
												<a href={menus["Cashflow"]}>Cashflow</a>
											</div>
										</div>
									{/if}
								</div>
							{/if}

						</div>
					</Device>
					<Device type="mobile">
						<div class="flex-1 align-items-center justify-content-center d-flex"><img class="bbLogo" src='/ui/src/contenttheme/{settings["theme"]}/logo-icon.svg' alt="logo"></div>
					</Device>
					<Device type="desktop">
						<div class="bbUser ms-auto">
							<CompanySwitch data={settings} device={device()}/>
						</div>
					</Device>
			</div>
		</div>
		<div class="flex-1"></div>
	</header>
	{/if}
</div>

<svelte:window bind:scrollY={scrollY} />

<style>
	header {border-bottom:1px solid var(--border-color-light); padding:12px 0; z-index: 100; transition:padding 0.3s ease; height:65px;}
	header.sticky {padding:5px 0; height:auto; top:0;}
	header.hamActive {z-index: 505 !important;}
	.hdrPh {height: 65px;}
	.bbLogo {display:block; max-width:50px; max-height:28px; width:100%;}
	header.sticky .bbLogo {max-height:26px;}

	:global(body.ham .topNotice) {display:none !important;}

	.bbMenu a { font-weight: 600; color:var(--text-color); text-decoration: none !important; white-space: nowrap; word-break:keep-all;}
	.bbMenu > a {font-size:14px;position:relative;}
	.bbMenu > a[data-id] {margin-right:25px;}
	.bbMenu > a[data-id]:after {content:""; position:absolute; top:calc(50% - 6px); right:-22px; display:block; width:12px; height:12px; transition:all 0.2s ease; background-color: var(--text-color); -webkit-mask-image: url(/ui/src/content/icons/arrow-down.svg);mask-image: url(/ui/src/content/icons/arrow-down.svg);}
	.bbMenu > a[data-id]:hover:after, .bbMenu > a[data-id].active:after {background-color: var(--color-primary); transform:rotate(180deg);}
	header.sticky .bbMenu > a {font-size: 14px;}
	.bbMenu a:hover, .bbMenu a.active {color:var(--color-primary);}

	.bbSubMenu {margin-top:40px; transition:left 0.15s ease; min-width:150px;}
	.bbSubMenu a {display:block; padding:5px; white-space: nowrap; word-break:keep-all;}

	@media only screen and (max-width: 991px) {
        :global(body.contextOpen header, body.sheetOpen header ) {z-index: 10 !important;}
    }

</style>