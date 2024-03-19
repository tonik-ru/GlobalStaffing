export function calculateOriginalNumber(deductedNumber: number, percentageDeducted: number) {
	// Calculate the original number based on the deducted number and the percentage deducted
	const originalNumber = deductedNumber / (1 - percentageDeducted / 100);
	return originalNumber;
}
