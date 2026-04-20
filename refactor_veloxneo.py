import os
import glob

def replace_in_file(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    
    new_content = content.replace('Lada2108', 'VeloxNeo').replace('lada2108', 'veloxneo')
    
    if content != new_content:
        with open(filepath, 'w', encoding='utf-8') as f:
            f.write(new_content)
        print(f"Updated content in {filepath}")

def rename_files_and_dirs(root_dir):
    # Rename files and directories bottom-up to avoid path issues
    for root, dirs, files in os.walk(root_dir, topdown=False):
        for name in files:
            if 'Lada2108' in name or 'lada2108' in name:
                new_name = name.replace('Lada2108', 'VeloxNeo').replace('lada2108', 'veloxneo')
                old_path = os.path.join(root, name)
                new_path = os.path.join(root, new_name)
                os.rename(old_path, new_path)
                print(f"Renamed file: {old_path} -> {new_path}")
        
        for name in dirs:
            if 'Lada2108' in name or 'lada2108' in name:
                new_name = name.replace('Lada2108', 'VeloxNeo').replace('lada2108', 'veloxneo')
                old_path = os.path.join(root, name)
                new_path = os.path.join(root, new_name)
                os.rename(old_path, new_path)
                print(f"Renamed dir: {old_path} -> {new_path}")

def main():
    # 1. Rename the base directory first
    old_base_dir = 'Code/Game/Vehicle/Lada2108'
    new_base_dir = 'Code/Game/Vehicle/VeloxNeo'
    if os.path.exists(old_base_dir):
        os.rename(old_base_dir, new_base_dir)
        print(f"Renamed base directory: {old_base_dir} -> {new_base_dir}")

    # 2. Rename all files and directories under Code/ and Assets/
    rename_files_and_dirs('Code')
    rename_files_and_dirs('Assets')

    # 3. Replace content in relevant file extensions
    extensions = ['*.cs', '*.razor', '*.scss', '*.prefab', '*.scene']
    for ext in extensions:
        for filepath in glob.glob(f"Code/**/{ext}", recursive=True):
            replace_in_file(filepath)
        for filepath in glob.glob(f"Assets/**/{ext}", recursive=True):
            replace_in_file(filepath)

if __name__ == '__main__':
    main()
