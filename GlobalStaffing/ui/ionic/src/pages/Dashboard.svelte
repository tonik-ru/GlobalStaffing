<script>
  import { onMount } from "svelte";
  import Dashbaord from '../../../src/components/Dashboard/Dashboard.svelte';

  let tabs = [
    { label: "Dashboard", icon: "videocam", tab: "dashboard", component: Dashbaord },
    { label: "Gift Cards", icon: "musical-note", tab: "giftcards", component: Dashbaord },
    { label: "Pay", icon: "musical-note", tab: "pay", component: Dashbaord },
    { label: "Deposit", icon: "musical-note", tab: "deposit", component: Dashbaord },
    { label: "Settings", icon: "musical-note", tab: "settings", component: Dashbaord },
  ];
  let selected;

  console.log("Init IonTabs", tabs, selected);

  let tries = 0;
  const selectTab = () => {
    const controller = document.querySelector("ion-tabs");
    // @ts-ignore
    if (controller.select) {
      // @ts-ignore
      controller.select(selected);
    } else if (tries < 300) {
      setTimeout(() => {
        tries++;
        selectTab();
      }, 1);
    }
  };

  onMount(() => {
    if (selected) {
      selectTab();
    }
  });

  const tabsChange = event => {
    console.log("Tabs change", event.detail.tab);
  };
</script>

<ion-router />
<ion-tabs on:ionTabsDidChange={tabsChange}>
  {#each tabs as tab}
    <ion-tab tab={tab.tab}>
      <svelte:component this={tab.component} />
    </ion-tab>
  {/each}

  <ion-tab-bar slot="bottom" selected-tab={selected}>
    {#each tabs as tab}
      <ion-tab-button tab={tab.tab}>
        <ion-label>{tab.label}</ion-label>
        <ion-icon name={tab.icon} />
      </ion-tab-button>
    {/each}

  </ion-tab-bar>
</ion-tabs>
