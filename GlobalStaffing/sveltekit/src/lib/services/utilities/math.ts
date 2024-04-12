export function calculateOriginalNumber(deductedNumber: number, percentageDeducted: number) {
	// Calculate the original number based on the deducted number and the percentage deducted
	const originalNumber = deductedNumber / (1 - percentageDeducted / 100);
	return originalNumber;
}

export function calculatePercentage(amount, total, round = 0) {
	if (total === 0) {
		return 0;
	}
	return Number(Math.round((amount / total) * 100).toFixed(round));
}

export function calculatePercentDifference(previousValue, currentValue, round = 0) {
	if (previousValue === 0) {
		// throw new Error("Previous value cannot be zero when calculating percent difference.");
		return 0;
	}
	return Number(Math.round(((currentValue - previousValue) / previousValue) * 100).toFixed(round));
}
