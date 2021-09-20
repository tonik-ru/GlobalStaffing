<%@ Page Language="vb" Async="true" AutoEventWireup="false" CodeBehind="UITest.aspx.vb" Inherits="GlobalStaffing.UITest" %>

<link href="/ui/public/build/bba-bundle-top.css" rel="stylesheet" />
<link href="/ui/public/build/bba-bundle.css" rel="stylesheet" />
<link href="/ui/public/index.css" rel="stylesheet" />
<style>
		:root {
    --text-color: #13171E;
    --text-muted: #6A768B;
    --link-color: #1c60d6;
    --link-hover-color: #0056b3;
    --color-primary: #1c60d6;
    --color-danger: #dc3545;
    --color-success: #28a745;
    --color-warning: #ffc107;
    --color-muted: #6A768B;
    --bg-primary: #1c60d6;
    --bg-primary-text: white;
    --bg-primary-hover: #1c407b;
    --bg-primary-hover-text: white;
    --bg-default: #F2F4F6;
    --bg-default-hover: #e1e3e5;
    --default-wire-border: #e1e3e5;
    --bg-danger-text: white;
    --bg-warning-text: #13171E;
    --bg-success-text: white;
    --tabs-color-default: #515b6c;
    --tabs-color-active: #214ee2;
    --header-bg-primary: #0c244c;
    --header-bg-secondary: #1E4B99;
    --header-bg-mobile: #18489a;
    --hamburger-bg: #18489a;
    --hamburger-boxbg:#0000006e;
    --hamburger-icons-primary: #c2dcff69;
    --icon-fill-primary: #4471dc;
    --icon-fill-primary-alt: #1A3157;
    --icon-fill-accent: #f9be18;
    --table-th-bg: #f7f8fa;
    --table-th-border-color: #dfe2ef;
    --table-th-text-color: #6a7286;
    --menu-button-bg: #EFF2F8;
    --dropdown-option-select-bg: #91b99a;
    --shadow-normal: 0 3px 27px rgba(4, 28, 72, 0.05);
    --shadow-popup: 0 3px 20px rgba(0,0,0,0.1);
    --shadow-ss: 0 4px 7px -2px rgba(0, 0, 0, 0.09);
    --shadow-s: 0px 2px 8px -2px rgba(7, 22, 64, 0.08);
    --shadow-m: 0px 2px 19px -4px rgb(10 27 74 / 8%);
    --shadow-l: 0px 2px 49px -5px rgba(7, 22, 64, 0.12);
    --border-color :#DCE1E8;
    --border-color-hover :#bac4d2;
    --border-color-light :#e7e7e7;
    --border-radius: 5px;
} 
	</style>
<script type='module' src='/ui/public/build/main.js<%=cacheVersion%>'></script>

<div class="p20">

    <div id="bbaSvelte-UITester"></div>

    <hr style="margin:50px 0;">
    <h3 style="font-size:22px; margin:10px 0 60px;">Components Tester</h3>
    <div id="bbaSvelte-Invoices"></div>

</div>
<link href="/ui/public/build/bba-bundle-bottom.css" rel="stylesheet" />
