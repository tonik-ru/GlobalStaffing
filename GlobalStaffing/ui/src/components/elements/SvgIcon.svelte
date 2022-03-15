<!--
    BBA SvgIcon
    Developers: Kawsar Ahmed, Nejc Fleimisch Bezlaj
    Example of use:
        <SvgIcon icon="close-white" size="md" fill="blue" />
-->
<script lang="ts">
    import 'external-svg-loader';
    import { isProduction, src } from '../../services/utilities/general';

    export let icon: string = ''; // icon name from icons folder only.
    export let size: string | number = 'xs';
    export let sizeH: any = undefined;
    export let iconAlign: string = ''; // for parent component of SvgIcon, like Button
    export let className = '';
    export let coinCode: string = ''; // if coinCode exists icon will be replaced with crypto coin logo
    export let coinAmount = undefined; // if coinCode exists icon will be replaced with crypto coin logo
    export let showCoinCode = coinCode != '' ? true : false; // will show coin code text next to icon
    export let text: string = '';
    export let fill: string = '';
    export let fiatAmountHide = undefined; // hide fiat amount and stablecoins
    export let fiatHide = undefined; // hide element instance completely if fiat

    let isFiat = false;
    if ((fiatAmountHide && coinAmount != undefined) || fiatHide) {
        let c = coinCode.toLowerCase();
        if (c == 'usdc' || c == 'usdt' || c == 'usd' || c == 'eur') {
            coinAmount = '';
            isFiat = true;
        }
    }

    //made compatible even if icon name passed with/wihtout .svg extension
    $: icon =
        coinCode == ''
            ? icon.replace(/\.svg+$/g, '')
            : coinCode.replace(/\.svg+$/g, '').toLowerCase();

    //subfolder icons can be used by mentioning folder name like icon="crypto/btc"
    let _source = coinCode == '' ? `${src}/content/icons/` : `${src}/content/icons/crypto/`;
</script>

{#if (icon || coinCode) && (!fiatHide || (fiatHide && !isFiat))}
    {#if showCoinCode || text != '' || coinAmount != undefined}
        <span class="d-flex i-vc nowrap">
            {#key icon}
                <svg
                    data-cache={isProduction ? '86400' : 'disabled'}
                    data-src={`${_source}${icon}.svg`}
                    data-unique-ids="disabled"
                    data-css-scoping="enabled"
                    fill={fill ? fill : 'currentColor'}
                    class="{iconAlign} {typeof size == 'string' ? size : ''} {className}"
                    style={typeof size == 'number'
                        ? `width:${size}px;max-height:${sizeH ? sizeH : size}px;`
                        : undefined}
                    {...$$restProps} />
            {/key}
            <span class="ms-1 nowrap lh-1 fs90 mfs80"
                >{coinAmount != undefined ? coinAmount + ' ' : ''}{showCoinCode
                    ? coinCode
                    : ''}{text}</span>
        </span>
    {:else}
        {#key icon}
            <svg
                data-cache={isProduction ? '86400' : 'disabled'}
                data-src={`${_source}${icon}.svg`}
                data-unique-ids="disabled"
                data-css-scoping="enabled"
                fill={fill ? fill : 'currentColor'}
                class="{iconAlign} {typeof size == 'string' ? size : ''} {className}"
                style={typeof size == 'number'
                    ? `width:${size}px;max-height:${sizeH ? sizeH : size}px;`
                    : undefined}
                {...$$restProps} />
        {/key}
    {/if}
{/if}

<style>
    .xxxxxs {
        width: 12px;
        flex-shrink: 0;
        height: 12px;
    }
    .xxxxs {
        width: 14px;
        flex-shrink: 0;
        height: 14px;
    }
    .xxxs {
        width: 16px;
        flex-shrink: 0;
        height: 16px;
    }
    .xxs {
        width: 18px;
        flex-shrink: 0;
        height: 18px;
    }
    .xs {
        width: 22px;
        flex-shrink: 0;
        height: 22px;
    }

    .sm {
        width: 32px;
        flex-shrink: 0;
        height: 32px;
    }

    .md {
        width: 45px;
        flex-shrink: 0;
        height: 45px;
    }

    .lg {
        width: 90px;
        flex-shrink: 0;
        height: 90px;
    }
    .xl {
        width: 120px;
        flex-shrink: 0;
        height: 120px;
    }
    .xxl {
        width: 160px;
        flex-shrink: 0;
        height: 160px;
    }

    .button-xs {
        width: auto;
        max-width: 12px;
        height: 12px;
        min-width: 12px;
    }
    .button-sm {
        width: auto;
        max-width: 15px;
        height: 15px;
        min-width: 15px;
    }
    .button-sm.left,
    .button-xs.left {
        margin-right: 6px;
    }
    .button-sm.right,
    .button-xs.right {
        margin-left: 6px;
    }
    .button-md {
        width: auto;
        max-width: 22px;
        height: 14px;
        min-width: 22px;
    }
    .button-lg {
        width: auto;
        max-width: 24px;
        height: 16px;
        min-width: 24px;
    }

    .left {
        margin-right: 5px;
    }
    .iconOnly.left {
        margin-right: 0;
    }

    .right {
        margin-left: 5px;
    }
    .iconOnly.right {
        margin-left: 0;
    }
</style>
