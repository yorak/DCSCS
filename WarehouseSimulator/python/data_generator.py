"""
Sample data generator for warehouse simulator

Generates realistic test data for:
- Inventory (SKU catalog)
- Initial placement (starting warehouse state)
- Infeed items
- Orders
"""

import random
import csv
from datetime import datetime, timedelta
from typing import List, Tuple


class DataGenerator:
    """Generate sample warehouse data"""

    def __init__(self, seed: int = 42):
        random.seed(seed)
        self.base_diameter = 1400  # mm
        self.base_width = 2000  # mm
        self.base_weight = 2500  # grams

    def generate_sku_properties(self) -> Tuple[float, float, float]:
        """Generate SKU physical properties with realistic variation"""
        # Width: ±5mm variation
        width = self.base_width + random.uniform(-5, 5)

        # Weight: ±2% variation
        weight = self.base_weight * (1 + random.uniform(-0.02, 0.02))

        # Diameter: some variation
        diameter = self.base_diameter + random.uniform(-50, 50)

        return diameter, width, weight

    def generate_inventory(self, num_skus: int = 2000, output_file: str = None) -> List[dict]:
        """
        Generate inventory (SKU catalog)

        Args:
            num_skus: Number of unique SKUs to generate
            output_file: Optional file path to save TSV

        Returns:
            List of SKU dictionaries
        """
        skus = []
        for i in range(num_skus):
            sku_id = 520000000 + i
            sku_code = str(1000000000 + random.randint(0, 999999999))
            diameter, width, weight = self.generate_sku_properties()

            sku = {
                'id': sku_id,
                'sku': sku_code,
                'diameter': round(diameter),
                'width': round(width),
                'weight': round(weight)
            }
            skus.append(sku)

        if output_file:
            self._write_tsv(output_file, skus, ['id', 'sku', 'diameter', 'width', 'weight'])

        return skus

    def generate_initial_placement(self, skus: List[dict], total_items: int = 2000,
                                   output_file: str = None) -> List[dict]:
        """
        Generate initial warehouse placement

        Args:
            skus: List of SKU dictionaries
            total_items: Total number of items to place
            output_file: Optional file path to save TSV

        Returns:
            List of placement dictionaries
        """
        placements = []
        items_placed = 0

        # Generate placements across channels
        while items_placed < total_items:
            # Random channel location
            handedness = random.choice(['L', 'R'])
            x = random.randint(0, 19)
            y = random.randint(0, 9)
            location = f"{handedness},{x},{y}"

            # Random SKU
            sku = random.choice(skus)

            # Random quantity (1-8 items per channel)
            count = min(random.randint(1, 8), total_items - items_placed)

            placement = {
                'location': location,
                'sku': sku['sku'],
                'count': count
            }
            placements.append(placement)
            items_placed += count

        if output_file:
            self._write_tsv(output_file, placements, ['location', 'sku', 'count'])

        return placements

    def generate_infeed(self, skus: List[dict], num_items: int = 2000,
                       start_time: datetime = None, duration_hours: int = 24,
                       output_file: str = None) -> List[dict]:
        """
        Generate infeed items

        Args:
            skus: List of SKU dictionaries
            num_items: Number of infeed items
            start_time: Start time for infeed
            duration_hours: Time span for infeed items
            output_file: Optional file path to save TSV

        Returns:
            List of infeed item dictionaries
        """
        if start_time is None:
            start_time = datetime(2024, 1, 3, 12, 0)

        infeed_items = []
        for i in range(num_items):
            item_id = 2000000000 + i
            sku = random.choice(skus)

            # Random arrival time within duration
            offset_seconds = random.uniform(0, duration_hours * 3600)
            create_time = start_time + timedelta(seconds=offset_seconds)

            item = {
                'id': item_id,
                'sku': sku['sku'],
                'diameter': sku['diameter'],
                'width': sku['width'],
                'weight': sku['weight'],
                'create_time': create_time.strftime('%-d.%-m.%Y %H:%M')
            }
            infeed_items.append(item)

        # Sort by create_time
        infeed_items.sort(key=lambda x: datetime.strptime(x['create_time'], '%d.%m.%Y %H:%M'))

        if output_file:
            self._write_tsv(output_file, infeed_items,
                           ['id', 'sku', 'diameter', 'width', 'weight', 'create_time'])

        return infeed_items

    def generate_orders(self, skus: List[dict], num_orders: int = 500,
                       start_time: datetime = None, duration_hours: int = 24,
                       output_file: str = None) -> List[dict]:
        """
        Generate orders

        Args:
            skus: List of SKU dictionaries
            num_orders: Number of orders to generate
            start_time: Start time for orders
            duration_hours: Time span for orders
            output_file: Optional file path to save TSV

        Returns:
            List of order line dictionaries
        """
        if start_time is None:
            start_time = datetime(2024, 1, 3, 12, 0)

        order_lines = []
        for i in range(num_orders):
            order_id = 890000000 + i

            # Random order time within duration
            offset_seconds = random.uniform(0, duration_hours * 3600)
            order_time = start_time + timedelta(seconds=offset_seconds)

            # Random number of lines per order (1-5)
            num_lines = random.randint(1, 5)

            for line_num in range(1, num_lines + 1):
                sku = random.choice(skus)

                # Random quantity (1-10 items)
                amount = random.randint(1, 10)

                order_line = {
                    'order_id': order_id,
                    'order_line': line_num,
                    'sku': sku['sku'],
                    'amount': amount,
                    'start_time': order_time.strftime('%-d.%-m.%Y %H:%M')
                }
                order_lines.append(order_line)

        # Sort by start_time
        order_lines.sort(key=lambda x: datetime.strptime(x['start_time'], '%d.%m.%Y %H:%M'))

        if output_file:
            self._write_tsv(output_file, order_lines,
                           ['order_id', 'order_line', 'sku', 'amount', 'start_time'])

        return order_lines

    def _write_tsv(self, file_path: str, data: List[dict], fieldnames: List[str]):
        """Write data to TSV file"""
        with open(file_path, 'w', newline='') as f:
            writer = csv.DictWriter(f, fieldnames=fieldnames, delimiter='\t')
            writer.writeheader()
            writer.writerows(data)

        print(f"Generated {len(data)} records in {file_path}")


def generate_all_sample_data(output_dir: str = '../data/samples'):
    """Generate all sample data files"""
    import os
    os.makedirs(output_dir, exist_ok=True)

    gen = DataGenerator(seed=42)

    print("Generating sample data...")
    print("-" * 50)

    # Generate inventory
    skus = gen.generate_inventory(
        num_skus=2000,
        output_file=f'{output_dir}/inventory.tsv'
    )

    # Generate initial placement
    gen.generate_initial_placement(
        skus=skus,
        total_items=2000,
        output_file=f'{output_dir}/initial_placement.tsv'
    )

    # Generate infeed
    start_time = datetime(2024, 1, 3, 12, 0)
    gen.generate_infeed(
        skus=skus,
        num_items=2000,
        start_time=start_time,
        duration_hours=24,
        output_file=f'{output_dir}/infeed.tsv'
    )

    # Generate orders
    gen.generate_orders(
        skus=skus,
        num_orders=500,
        start_time=start_time,
        duration_hours=24,
        output_file=f'{output_dir}/orders.tsv'
    )

    print("-" * 50)
    print("Sample data generation complete!")


if __name__ == "__main__":
    generate_all_sample_data()
