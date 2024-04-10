export function calculateOriginalNumber(deductedNumber: number, percentageDeducted: number) {
	// Calculate the original number based on the deducted number and the percentage deducted
	const originalNumber = deductedNumber / (1 - percentageDeducted / 100);
	return originalNumber;
}

export function calculatePercentage(amount, total, round = 0) {
	if (total === 0) {
		throw new Error('Total cannot be 0.'); // Avoid division by zero
	}
	return Number(Math.round((amount / total) * 100).toFixed(round));
}
