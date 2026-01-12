export function calculateOriginalNumber(deductedNumber: number, percentageDeducted: number) {
	// Calculate the original number based on the deducted number and the percentage deducted
	const originalNumber = deductedNumber / (1 - percentageDeducted / 100);
	return originalNumber;
}

export function calculatePercentage(amount: number, total: number, round = 0) {
	const a = Number(amount);
	const t = Number(total);
	if (!Number.isFinite(a) || !Number.isFinite(t) || t === 0) {
		return 0;
	}
	const pct = (a / t) * 100;
	const r = Number(pct.toFixed(round));
	return Number.isFinite(r) ? r : 0;
}

export function calculatePercentDifference(previousValue, currentValue, round = 0) {
	if (previousValue === 0) {
		return currentValue === 0 ? 0 : currentValue > 0 ? 100 : -100;
	}
	const percentDifference = ((currentValue - previousValue) / previousValue) * 100;
	let r = Number(percentDifference.toFixed(round));
	if (isNaN(r)) {
		return 0;
	}
	return r;
}

export function numberSetDecimals(num, decimals) {
	num = Number(num);
	if (Number.isInteger(num) || num.toFixed(decimals).replace(/0+$/, '').replace(/\.$/, '') === num.toString()) {
		return num;
	}
	return parseFloat(num.toFixed(decimals));
}

export function numberFormatDecimals(num: number, minDecimals = 2, maxDecimals = 4): string {
	num = Number(num);
	if (!Number.isFinite(num)) return '0.00';
	return num.toLocaleString('en-US', {
		minimumFractionDigits: minDecimals,
		maximumFractionDigits: maxDecimals,
		useGrouping: false
	});
}
